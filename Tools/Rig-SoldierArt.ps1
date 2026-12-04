[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Source,
    [string]$Blender = 'C:\Program Files\Blender Foundation\Blender 5.3\blender.exe',
    [string]$ReviewDirectory
)
# ADR-159: rebuilds the rigged SF Operator soldier (FBX plus 1024 px textures) from the Sketchfab .glb with
# Blender 5.3 in background mode. The .glb is not committed: download it from the pack's sourceUrl in
# Tools/art-sources.json and pass its path as -Source. Blender's FBX writer stamps the export time, so a rebuild
# changes the file hashes: run Tools/Update-ArtSources.ps1 afterwards and review the soldier captures.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (!(Test-Path -LiteralPath $Blender -PathType Leaf)) { throw "Blender not found: $Blender" }
if (!(Test-Path -LiteralPath $Source -PathType Leaf)) { throw "Source .glb not found: $Source" }
$out = Join-Path $root 'UnityProject/Assets/Shooter/Art/Soldiers/britdawgmasterfunk-sf-operator/Resources/SoldierArt/sfop'
$arguments = @('--background', '--factory-startup', '--python', (Join-Path $PSScriptRoot 'blender/rig_sf_operator.py'), '--', (Resolve-Path -LiteralPath $Source).Path, $out)
if ($ReviewDirectory) { $arguments += $ReviewDirectory }
$log = & $Blender @arguments 2>&1
$log | Where-Object { $_ -match '^(FINGERS|BODY|EXPORTED)' } | ForEach-Object { Write-Host $_ }
if ($LASTEXITCODE -ne 0 -or !($log -match '^EXPORTED')) { $log | Select-Object -Last 30 | ForEach-Object { Write-Warning $_ }; throw 'Soldier rig failed.' }
