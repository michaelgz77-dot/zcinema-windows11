#Requires -Version 7.2
param(
    [Parameter(Mandatory)] [string] $UnsignedExe,
    [Parameter(Mandatory)] [string] $Version,
    [Parameter(Mandatory)] [string] $OutputDirectory
)
$ErrorActionPreference = 'Stop'
$script = Join-Path $PSScriptRoot 'package.ps1'
$inputFile = Get-Item -LiteralPath $UnsignedExe
[xml]$config = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'signpath.xml')
$xml = $config.'artifact-configuration'
$rule = $xml.'zip-file'.'pe-file'
if ($rule.path -cne $inputFile.Name -or $rule.'product-name' -cne $inputFile.VersionInfo.ProductName -or
    $rule.'original-filename' -cne $inputFile.VersionInfo.OriginalFilename -or
    $xml.parameters.parameter.name -cne 'version' -or
    $rule.'product-version' -cne '${version}' -or $rule.'file-version' -cne '${version}' -or
    $rule.'authenticode-sign'.'hash-algorithm' -cne 'sha256') {
    throw 'SignPath artifact rule does not match build'
}

# Exercise the real publishing guard without a secret, a certificate or a signing request.
$denied = "$OutputDirectory-denied"
try {
    & $script -Version $Version -UnsignedExe $UnsignedExe -SignedExe $UnsignedExe -OutputDirectory $denied
    throw 'Unsigned file was accepted as signed'
} catch {
    if ($_.Exception.Message -notlike 'Expected a valid embedded Authenticode signature*NotSigned') { throw }
}
try {
    & $script -Version '0.0.0' -UnsignedExe $UnsignedExe -Preview -OutputDirectory $denied
    throw 'Mismatched version was accepted'
} catch {
    if ($_.Exception.Message -ne 'Unexpected executable name, product or version') { throw }
}
if (Test-Path -LiteralPath $denied) { throw 'Unexpected files produced after rejection' }

& $script -Version $Version -UnsignedExe $UnsignedExe -Preview -OutputDirectory $OutputDirectory
$zipName = "ZCinema-Win11-v$Version-x64-UNSIGNED-PREVIEW.zip"
$zip = Join-Path $OutputDirectory $zipName
$hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
if ((Get-Content -LiteralPath "$zip.sha256") -cne "$hash  $zipName" -or
    (Test-Path -LiteralPath (Join-Path $OutputDirectory 'notes.md')) -or
    (Test-Path -LiteralPath (Join-Path $OutputDirectory "ZCinema-Win11-v$Version-x64.zip"))) {
    throw 'Preview is missing its checksum or contains publishable outputs'
}
Write-Output 'Preview and negative tests passed. No signature or publication requested.'
