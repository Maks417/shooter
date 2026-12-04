[CmdletBinding()]
param(
    # n.n.n release number to point the README and the site at.
    [Parameter(Mandatory)][ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version,
    # The built installer; its size and SHA-256 go on the site. Defaults to Artifacts/deliveries/Shooter-Setup-<Version>.exe.
    [string]$InstallerPath = '',
    # Report what would change without writing.
    [switch]$Check
)
# One step for the release-link bump that every delivery commit used to make by hand: rewrites the version in the
# download and release-note links of README.md and site/index.html, and the installer size and SHA-256 on the site.
# It does not edit screenshot captions, docs/next-playable-build.md or the handoff (those are prose), and it does not
# publish anything: creating the GitHub release and pushing stay explicit steps.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$repoRoot = Split-Path -Parent $PSScriptRoot
if (!$InstallerPath) { $InstallerPath = Join-Path $repoRoot "Artifacts/deliveries/Shooter-Setup-$Version.exe" }
if (!(Test-Path -LiteralPath $InstallerPath -PathType Leaf)) { throw "Installer not found: $InstallerPath" }
$sizeMb = [math]::Round((Get-Item -LiteralPath $InstallerPath).Length / 1e6)  # decimal MB, as download pages show it
$sha = (Get-FileHash -LiteralPath $InstallerPath -Algorithm SHA256).Hash.ToLowerInvariant()

function Update-File([string]$RelativePath, [scriptblock]$Transform) {
    $path = Join-Path $repoRoot $RelativePath
    $before = [IO.File]::ReadAllText($path)
    $after = & $Transform $before
    if ($after -ceq $before) { Write-Host "unchanged: $RelativePath"; return }
    if ($Check) { Write-Host "would update: $RelativePath"; return }
    [IO.File]::WriteAllText($path, $after, [Text.UTF8Encoding]::new($false))
    Write-Host "updated: $RelativePath"
}

$links = {
    param($text)
    $text = [regex]::Replace($text, '(releases/(?:tag|download)/v)\d+\.\d+\.\d+', "`${1}$Version")
    [regex]::Replace($text, 'Shooter-Setup-\d+\.\d+\.\d+\.exe', "Shooter-Setup-$Version.exe")
}
Update-File 'README.md' {
    param($text)
    $text = & $links $text
    $text = [regex]::Replace($text, '(\*\*Download v)\d+\.\d+\.\d+( for Windows\*\*)', "`${1}$Version`${2}")
    [regex]::Replace($text, '(\*\*Status: playtest build\.\*\* v)\d+\.\d+\.\d+', "`${1}$Version")
}
Update-File 'site/index.html' {
    param($text)
    $text = & $links $text
    $text = [regex]::Replace($text, '(<small>v)\d+\.\d+\.\d+( · )\d+ MB', "`${1}$Version`${2}$sizeMb MB")
    $text = [regex]::Replace($text, '(<h2>Get v)\d+\.\d+\.\d+(</h2>)', "`${1}$Version`${2}")
    $text = [regex]::Replace($text, '(Windows installer · )\d+ MB', "`${1}$sizeMb MB")
    [regex]::Replace($text, '(?<![0-9a-f])[0-9a-f]{64}(?![0-9a-f])', $sha)
}
Write-Host "Release $Version · $sizeMb MB · sha256 $sha"
