#Requires -Version 7.2
param([Parameter(Mandatory)] [ValidatePattern('^\d+\.\d+\.\d+$')] [string] $Version)
$ErrorActionPreference = 'Stop'
$repo = 'michaelgz77-dot/zcinema-windows11'
if ($env:GITHUB_REPOSITORY -cne $repo -or $env:GITHUB_REF -cne 'refs/heads/main' -or
    $env:GITHUB_EVENT_NAME -cne 'workflow_dispatch' -or $env:GITHUB_SHA -notmatch '^[a-f0-9]{40}$') {
    throw 'Run this workflow manually from the upstream main branch'
}
$head = gh api "repos/$repo/git/ref/heads/main" --jq '.object.sha'
if ($LASTEXITCODE -ne 0 -or $head -cne $env:GITHUB_SHA) {
    throw 'Could not confirm the current main commit. Start a fresh run.'
}
$tag = "v$Version"
$refs = gh api "repos/$repo/git/matching-refs/tags/$tag" --jq '.[].ref'
if ($LASTEXITCODE -ne 0 -or $refs -contains "refs/tags/$tag") {
    throw "Cannot confirm that tag $tag is unused"
}
$releases = gh api "repos/$repo/releases" --paginate --jq '.[].tag_name'
if ($LASTEXITCODE -ne 0 -or $releases -contains $tag) {
    throw "Cannot confirm that release $tag is unused. Check existing drafts."
}
Write-Host "Ready for $tag from $head"
