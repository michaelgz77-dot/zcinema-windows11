param(
    [Parameter(Mandatory)]
    [string] $OutputDirectory,
    [string] $ExpectedVersion
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

# Build from source in a fresh directory, without using any previous binaries.
$work = (New-Item -ItemType Directory -Path $OutputDirectory).FullName
foreach ($item in 'src', 'tests', 'build.cmd') {
    Copy-Item -LiteralPath (Join-Path $root $item) -Destination $work -Recurse
}

& (Join-Path $work 'build.cmd')
if ($LASTEXITCODE -ne 0) { throw "Build failed ($LASTEXITCODE)" }
& (Join-Path $work 'tests/test.cmd') --offline
if ($LASTEXITCODE -ne 0) { throw "Offline tests failed ($LASTEXITCODE)" }

$exe = Get-Item -LiteralPath (Join-Path $work 'ZCinema-Win11.exe')
$metadata = $exe.VersionInfo
if ($metadata.ProductName -ne 'ZCinema-Win11' -or
    $metadata.FileVersion -notmatch '^\d+\.\d+\.\d+\.\d+$' -or
    $metadata.ProductVersion -ne $metadata.FileVersion) {
    throw 'Missing or inconsistent product metadata'
}
if ($env:GITHUB_REF_TYPE -eq 'tag' -and
    $env:GITHUB_REF_NAME -ne ('v' + ([version]$metadata.FileVersion).ToString(3))) {
    throw 'The release tag does not match the executable version'
}
if ($ExpectedVersion -and $metadata.FileVersion -cne "$ExpectedVersion.0") {
    throw "Expected $ExpectedVersion.0, got $($metadata.FileVersion)"
}
if ((Get-AuthenticodeSignature -LiteralPath $exe.FullName).Status -ne 'NotSigned') {
    throw 'Expected an unsigned compiler output'
}

$package = (New-Item -ItemType Directory -Path (Join-Path $work 'package')).FullName
Copy-Item -LiteralPath $exe.FullName -Destination $package
foreach ($file in 'LICENSE', 'README.md', 'README.en.md', 'CODE_SIGNING.md') {
    Copy-Item -LiteralPath (Join-Path $root $file) -Destination $package
}
$hash = (Get-FileHash -LiteralPath $exe.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
"$hash  $($exe.Name)" | Set-Content -LiteralPath (Join-Path $package 'SHA256SUMS.txt') -Encoding ascii
Write-Output "$($metadata.ProductName) $($metadata.ProductVersion) x64, SHA-256 $hash"
