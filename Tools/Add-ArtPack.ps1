[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('Weapons', 'Environment', 'Soldiers', 'Fx')][string]$Category,
    # Folder name under Art/<Category>/ and the pack id in the manifest, e.g. author-model-name.
    [Parameter(Mandatory)][ValidatePattern('^[a-z0-9][a-z0-9-]*$')][string]$PackId,
    [Parameter(Mandatory)][string]$Title,
    [Parameter(Mandatory)][string]$Author,
    [Parameter(Mandatory)][ValidatePattern('^https://')][string]$SourceUrl,
    [Parameter(Mandatory)][ValidateSet('CC0-1.0', 'CC-BY-4.0', 'CC-BY-3.0')][string]$License,
    # Required for CC-BY: the credit line, naming the work, author, licence and any changes made.
    [string]$Attribution = '',
    # What the files are and how they were obtained or changed.
    [string]$Notes = ''
)
# Registers a licensed art pack (ADR-124, ADR-160) in one step instead of hand-editing Tools/art-sources.json:
# adds the pack entry, pins every file under UnityProject/Assets/Shooter/Art/<Category>/<PackId>/ (Update-ArtSources),
# regenerates CREDITS.md and runs the provenance check. Put the files in that folder first (pack a .gltf with
# Tools/pack_gltf_glb.py); the folder is created when missing so you can see where they go. Open Unity afterwards so
# the postprocessors import the files, and commit the .meta files. Re-run with the same -PackId to re-pin after
# changing files; the pack entry is then left as it is.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$repoRoot = [IO.Path]::GetFullPath((Split-Path -Parent $PSScriptRoot))
$manifestPath = Join-Path $PSScriptRoot 'art-sources.json'
$packDirectory = Join-Path $repoRoot "UnityProject/Assets/Shooter/Art/$Category/$PackId"
if ($License -ne 'CC0-1.0' -and !$Attribution.Trim()) { throw 'CC-BY packs need -Attribution (work, author, licence and changes).' }

$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
$existing = @($manifest.packs | Where-Object { [string]$_.id -ceq $PackId })
if (!(Test-Path -LiteralPath $packDirectory -PathType Container)) {
    $null = New-Item -ItemType Directory -Path $packDirectory
    Write-Host "Created $packDirectory. Put the art files there (runtime-loaded files under a Resources/ subfolder), then run this again."
    exit 0
}
$allowed = @('.fbx', '.glb', '.png', '.tga', '.jpg', '.hdr')
$artFiles = @(Get-ChildItem -LiteralPath $packDirectory -Recurse -File | Where-Object { $_.Extension -ne '.meta' })
$unsupported = @($artFiles | Where-Object { $_.Extension -notin $allowed -and $_.Extension -ne '.json' })
if ($unsupported.Count) { throw "Unsupported file types (allowed: $($allowed -join ' ')): $(($unsupported | ForEach-Object Name) -join ', ')" }
if (!@($artFiles | Where-Object { $_.Extension -in $allowed }).Count) { throw "No art files under $packDirectory yet." }

if ($existing.Count) { Write-Host "Pack '$PackId' is already listed; re-pinning its files only." }
else {
    $entry = [ordered]@{ id = $PackId; title = $Title; author = $Author; sourceUrl = $SourceUrl; license = $License }
    if ($Attribution.Trim()) { $entry.attribution = $Attribution.Trim() }
    $entry.notes = $Notes.Trim()
    $out = [ordered]@{ schemaVersion = 1; policy = $manifest.policy; packs = @($manifest.packs) + @([pscustomobject]$entry); files = @($manifest.files) }
    [IO.File]::WriteAllText($manifestPath, (($out | ConvertTo-Json -Depth 6) -replace "`r`n", "`n") + "`n")
    Write-Host "Added pack '$PackId' ($License) by $Author."
}
& (Join-Path $PSScriptRoot 'Update-ArtSources.ps1')
& python (Join-Path $PSScriptRoot 'generate_credits.py')
if ($LASTEXITCODE -ne 0) { throw 'Credits generation failed.' }
& (Join-Path $PSScriptRoot 'Test-SourceProvenance.ps1') | Select-Object -Last 8
if ($LASTEXITCODE -ne 0) { Write-Warning 'Provenance check failed. New files need their Unity .meta files: open the project once, then run Test-SourceProvenance.ps1 again.' ; exit 1 }
Write-Host "Pack '$PackId' pinned. Open Unity so the files import, commit the .meta files, then follow docs/adding-content.md for the catalog step."
