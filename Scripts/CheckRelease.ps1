#Requires -Version 7
<#
.SYNOPSIS
    Checks whether a version can be released and shows the release notes it would get.
.DESCRIPTION
    Used by the Release workflow, and can be run locally before starting it. It only reads: it creates no tag and
    no release. It needs the gh CLI and a clone with all tags (git fetch --tags).

    The markdown report goes to the output. The script exits with 1 when something has to be fixed first.
.EXAMPLE
    ./Scripts/CheckRelease.ps1 -Version 6.2.0-beta.1 -Commit origin/main
#>
param(
    [Parameter(Mandatory)][string]$Version,
    [string]$Commit = 'HEAD',
    [string]$Branch = $Commit,
    [string]$Repository = 'Mapsui/Mapsui',
    # When set, the release notes and release.json, which the publish job needs, are written to this folder.
    [string]$OutputFolder
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
# The notes contain emoji, which gh writes as UTF-8. The Windows console default would garble them.
[Console]::OutputEncoding = [System.Text.UTF8Encoding]::new()

$versionPattern = '^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)(-(alpha|beta|rc|preview)\.(0|[1-9]\d*))?$'
$labelPrefix = 'PR type:'
$problems = [System.Collections.Generic.List[string]]::new()

function Write-Report([string[]]$Details) {
    "# Release $Version from $Branch"
    ''
    if ($problems.Count -gt 0) {
        '## ❌ Fix this first'
        ''
        $problems | ForEach-Object { "- $_" }
        ''
    }
    $Details
}

if ($Version -cnotmatch $versionPattern) {
    $problems.Add("``$Version`` is not a valid version. Use for example ``6.2.0`` or ``6.2.0-beta.1``, without a leading ``v``.")
    Write-Report
    exit 1
}

$newVersion = [semver]$Version
$isPrerelease = [bool]$newVersion.PreReleaseLabel
$sha = git rev-parse "$Commit^{commit}"

# Tags that are not versions, such as pages-v4-frozen-2026-07-26, are left out.
$allVersions = @(git tag) -cmatch $versionPattern | ForEach-Object { [semver]$_ }
$versionsOnBranch = @(git tag --merged $sha) -cmatch $versionPattern | ForEach-Object { [semver]$_ } | Sort-Object
$highestOnBranch = $versionsOnBranch | Select-Object -Last 1

if ($allVersions -contains $newVersion) {
    $problems.Add("Tag ``$Version`` already exists.")
}
elseif ($highestOnBranch -and $newVersion -lt $highestOnBranch) {
    $problems.Add("``$Version`` is lower than ``$highestOnBranch``, which is already released from this branch.")
}

# The notes of a stable release cover everything since the previous stable release, also what was in its betas.
$previous = $versionsOnBranch |
    Where-Object { $_ -lt $newVersion -and ($isPrerelease -or -not $_.PreReleaseLabel) } |
    Select-Object -Last 1

if (-not $previous) {
    $problems.Add('There is no earlier version on this branch to compare with.')
    Write-Report
    exit 1
}

# This is what the 'Generate release notes' button does. It does not need the tag to exist.
$notes = (gh api "repos/$Repository/releases/generate-notes" -f "tag_name=$Version" -f "target_commitish=$sha" `
    -f "previous_tag_name=$previous" --jq .body) -join "`n"

$pullRequests = [regex]::Matches($notes, '/pull/(\d+)') | ForEach-Object { [int]$_.Groups[1].Value } | Sort-Object -Unique
foreach ($number in $pullRequests) {
    $pullRequest = gh api "repos/$Repository/issues/$number" --jq '{title, url: .html_url, labels: [.labels[].name]}' | ConvertFrom-Json
    $typeLabels = @($pullRequest.labels | Where-Object { $_.StartsWith($labelPrefix, [StringComparison]::Ordinal) })
    if ($typeLabels.Count -eq 1) { continue }

    $found = $typeLabels.Count -eq 0 ? "has no ``$labelPrefix`` label" : "has more than one type label ($($typeLabels -join ', '))"
    $problems.Add("[#$number]($($pullRequest.url)) $($pullRequest.title) **$found**")
}

if (-not $pullRequests) {
    $problems.Add("No pull requests were merged since ``$previous``.")
}

# Short links keep the list readable; the published notes keep the full text that GitHub generates.
$list = $notes -replace '<!--[\s\S]*?-->\s*', '' -replace ' by @\S+ in (https://\S+/pull/(\d+))', ' [#$2]($1)'

Write-Report @(
    "- Previous version: ``$previous``"
    "- Commit: ``$($sha.Substring(0, 9))``"
    "- Kind: $($isPrerelease ? 'pre-release' : 'stable release')"
    "- Pull requests: $(@($pullRequests).Count)"
    ''
    $list
)

if ($OutputFolder) {
    New-Item -ItemType Directory -Force $OutputFolder | Out-Null
    Set-Content -Path (Join-Path $OutputFolder 'release-notes.md') -Value $notes

    # A patch of an older version must not take over the 'Latest' mark from a newer stable version.
    $hasNewerStable = [bool]($allVersions | Where-Object { -not $_.PreReleaseLabel -and $_ -gt $newVersion })
    @{ prerelease = $isPrerelease; latest = -not $isPrerelease -and -not $hasNewerStable } | ConvertTo-Json |
        Set-Content -Path (Join-Path $OutputFolder 'release.json')
}

if ($problems.Count -gt 0) { exit 1 }
