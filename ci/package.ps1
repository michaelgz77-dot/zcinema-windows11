#Requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [ValidatePattern('^\d+\.\d+\.\d+$')] [string] $Version,
    [Parameter(Mandatory)] [string] $UnsignedExe,
    [Parameter(Mandatory)] [string] $OutputDirectory,
    [Parameter(Mandatory, ParameterSetName='Signed')] [string] $SignedExe,
    [Parameter(Mandatory, ParameterSetName='Preview')] [switch] $Preview
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = Split-Path -Parent $PSScriptRoot
$exeName = 'ZCinema-Win11.exe'

function Read-BuildInfo([string] $Path) {
    $file = Get-Item -LiteralPath $Path
    $info = $file.VersionInfo
    if ($file.Name -cne $exeName -or $info.OriginalFilename -cne $exeName -or
        $info.ProductName -cne 'ZCinema-Win11' -or $info.FileVersion -cne "$Version.0" -or
        $info.ProductVersion -cne "$Version.0") {
        throw 'Unexpected executable name, product or version'
    }
    $pe = [System.Reflection.PortableExecutable.PEReader]::new($file.OpenRead())
    try {
        $headers = $pe.PEHeaders
        if ($headers.CoffHeader.Machine -ne 'Amd64' -or $headers.PEHeader.Magic -ne 'PE32Plus') {
            throw 'Expected an x64 PE executable'
        }
        [pscustomobject]@{
            File = $file
            Header = $headers.PEHeaderStartOffset
            CertTable = $headers.PEHeader.CertificateTableDirectory
        }
    } finally { $pe.Dispose() }
}

function Assert-SignedBuild($Unsigned, $Signed) {
    $sig = Get-AuthenticodeSignature -LiteralPath $Signed.File.FullName
    if ($sig.Status -ne 'Valid' -or $sig.SignatureType -ne 'Authenticode') {
        throw "Expected a valid embedded Authenticode signature, got $($sig.Status)"
    }
    $publisher = $sig.SignerCertificate.GetNameInfo('SimpleName', $false)
    if ($publisher -ne 'SignPath Foundation' -or $null -eq $sig.TimeStamperCertificate) {
        throw "Expected a timestamped signature from SignPath Foundation, got $publisher"
    }

    # This compiler produces aligned PE32+ files. Only the checksum, certificate
    # directory and appended certificate table may differ from the CI build.
    $length = $Unsigned.File.Length
    if ($length % 8 -ne 0 -or $Signed.Header -ne $Unsigned.Header -or
        $Signed.CertTable.RelativeVirtualAddress -ne $length -or $Signed.CertTable.Size -le 0 -or
        $Signed.File.Length -ne ($length + $Signed.CertTable.Size)) {
        throw 'Unexpected certificate table or image size'
    }
    $before = [IO.File]::ReadAllBytes($Unsigned.File.FullName)
    $after = [IO.File]::ReadAllBytes($Signed.File.FullName)
    foreach ($bytes in ($before, $after)) {
        [Array]::Clear($bytes, $Unsigned.Header + 64, 4)
        [Array]::Clear($bytes, $Unsigned.Header + 144, 8)
    }
    if (![System.Collections.StructuralComparisons]::StructuralEqualityComparer.Equals(
        $before, [byte[]]$after[0..($length - 1)])) {
        throw 'The signed executable differs from the original build'
    }
    Write-Host "Verified $publisher signature and timestamp for $Version"
}

$original = Read-BuildInfo $UnsignedExe
if ($original.CertTable.Size -ne 0 -or $original.CertTable.RelativeVirtualAddress -ne 0) {
    throw 'Expected the original unsigned build'
}
$stem = "ZCinema-Win11-v$Version-x64"
if ($PSCmdlet.ParameterSetName -eq 'Preview' -and $Preview) {
    $selected = $original
    $stem += '-UNSIGNED-PREVIEW'
} else {
    $selected = Read-BuildInfo $SignedExe
    Assert-SignedBuild $original $selected
}

# Assemble the download from an allowlist, never from the provider's entire ZIP.
$out = (New-Item -ItemType Directory -Path $OutputDirectory).FullName
$stage = (New-Item -ItemType Directory -Path (Join-Path $out 'files')).FullName
$docs = 'LICENSE', 'README.md', 'README.en.md', 'CODE_SIGNING.md'
foreach ($doc in $docs) {
    Copy-Item -LiteralPath (Join-Path $root $doc) -Destination $stage
}
Copy-Item -LiteralPath $selected.File.FullName -Destination (Join-Path $stage $exeName)
$hash = (Get-FileHash -LiteralPath (Join-Path $stage $exeName) -Algorithm SHA256).Hash.ToLowerInvariant()
"$hash  $exeName" | Set-Content -LiteralPath (Join-Path $stage 'SHA256SUMS.txt') -Encoding ascii
$zip = Join-Path $out "$stem.zip"
[IO.Compression.ZipFile]::CreateFromDirectory($stage, $zip)

# Check the exact contents after extraction, including the signed file bytes.
$check = Join-Path $out 'extracted'
[IO.Compression.ZipFile]::ExtractToDirectory($zip, $check)
$files = @(Get-ChildItem -LiteralPath $check -Force -Name)
if (Compare-Object ($docs + @($exeName, 'SHA256SUMS.txt')) $files -CaseSensitive) {
    throw 'Unexpected ZIP contents'
}
if ((Get-FileHash -LiteralPath (Join-Path $check $exeName)).Hash -ne $hash -or
    (Get-Content -LiteralPath (Join-Path $check 'SHA256SUMS.txt')) -cne "$hash  $exeName") {
    throw 'The packaged executable does not match its checksum'
}
$zipHash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
"$zipHash  $stem.zip" | Set-Content -LiteralPath "$zip.sha256" -Encoding ascii
Write-Host "$stem.zip SHA-256 $zipHash"
if ($Preview) { return }
$template = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'release-notes.md') -Raw
$template.Replace('{version}', $Version).Replace('{zipHash}', $zipHash).Replace('{exeHash}', $hash) |
    Set-Content -LiteralPath (Join-Path $out 'notes.md') -Encoding utf8NoBOM
