[CmdletBinding()]
param([Parameter(Mandatory)][string]$BuildRunDirectory, [ValidateRange(30,120)][int]$TimeoutSeconds = 45,
    # ADR-136: with a map cache, each product map is also loaded in a short diagnostic TDM run, and the wrapper fails on
    # a runtime NavMesh fallback (when the cache ships nav-install), a non-licensed sky or surface, realtime probes off or
    # missing linear fog. Without it only the code-owned bootstrap scene is smoked.
    [string]$MapCacheRoot = '', [ValidateRange(60,600)][int]$MapTimeoutSeconds = 180)
. (Join-Path $PSScriptRoot 'Unity.Common.ps1')
$unity = Get-ShooterUnity
$buildRoot = (Resolve-Path -LiteralPath $BuildRunDirectory).Path
$manifest = Get-Content -LiteralPath (Join-Path $buildRoot 'build-manifest.json') -Raw | ConvertFrom-Json
if ($manifest.result -cne 'Succeeded' -or $manifest.toolchainHash -cne $unity.LockHash) { throw 'Build manifest does not match the locked toolchain.' }
$run = New-ShooterRun "smoke-$($manifest.target.ToLowerInvariant())" $unity
try {
    if ($manifest.target -cnotin @('Client', 'Server')) { throw 'Unknown smoke build target.' }
    Assert-ShooterPackedProvenance $manifest
    $player = Join-Path $buildRoot 'player/Shooter.exe'
    $log = Join-Path $run.Path 'player.log'
    $arguments = @('-batchmode','-logFile',$log,'-shooterSmokeSeconds','2','-shooterProfile','Low')
    if ($manifest.target -eq 'Server') { $arguments += '-nographics' } else { $arguments += '-force-d3d11' }
    Invoke-ShooterProcess -Executable $player -ProcessArguments $arguments -WorkingDirectory (Split-Path -Parent $player) -LogPath (Join-Path $run.Path 'process.log') -TimeoutSeconds $TimeoutSeconds
    if (!(Test-Path -LiteralPath $log -PathType Leaf)) { throw 'Player produced no fresh smoke log.' }
    $readyMarker = 'SHOOTER_READY_' + $manifest.target.ToUpperInvariant()
    $ready = $false
    $completedTicks = $null
    foreach ($line in (Get-Content -LiteralPath $log)) {
        if ($line.Contains('SHOOTER_FAILURE')) { throw 'Player reported SHOOTER_FAILURE.' }
        if ($line -ceq $readyMarker) { $ready = $true }
        if ($line.Contains('SHOOTER_SMOKE_PASS')) {
            if (!$ready -or $null -ne $completedTicks -or
                $line -cnotmatch ('^SHOOTER_SMOKE_PASS mode=' + $manifest.target + ' ticks=([0-9]+)$')) {
                throw 'Player smoke marker is malformed, duplicated, has the wrong mode or precedes readiness.'
            }
            [uint64]$ticks = 0
            if (![uint64]::TryParse($Matches[1], [ref]$ticks) -or $ticks -lt 60) { throw 'Player smoke marker must report at least 60 completed ticks.' }
            $completedTicks = $ticks
        }
    }
    if (!$ready -or $null -eq $completedTicks) { throw 'Player did not produce ready and successful smoke markers.' }
    $run.Report['completedTicks'] = $completedTicks
    if ($MapCacheRoot) {
        if ($manifest.target -cne 'Client') { throw 'Map smoke needs a client build.' }
        $cache = (Resolve-Path -LiteralPath $MapCacheRoot).Path
        $requirePrebuilt = Test-Path -LiteralPath (Join-Path $cache 'nav-install/nav-install.json') -PathType Leaf
        $maps = [ordered]@{ 'training-compound' = 'TDM-5v5-v1'; 'depot-yard' = 'TDM-5v5-depot-v1'; 'oil-depot' = 'TDM-5v5-oil-v1' }
        $mapReports = @()
        foreach ($mapId in $maps.Keys) {
            $mapOut = Join-Path $run.Path "map-$mapId"
            $null = New-Item -ItemType Directory -Path $mapOut -Force
            $mapLog = Join-Path $mapOut 'player.log'
            $mapArguments = @('-force-d3d11','-logFile',$mapLog,'-shooterProfile','Low','-shooterBenchmark',$maps[$mapId],
                '-shooterBenchmarkOutput',$mapOut,'-shooterBenchmarkDiagnostic','true','-shooterPreconditionSeconds','0',
                '-shooterMapCache',$cache,'-shooterToolchainLock',(Join-Path (Get-ShooterRoot) 'toolchain-lock.json'))
            Invoke-ShooterProcess -Executable $player -ProcessArguments $mapArguments -WorkingDirectory (Split-Path -Parent $player) -LogPath (Join-Path $mapOut 'process.log') -TimeoutSeconds $MapTimeoutSeconds
            if (!(Test-Path -LiteralPath $mapLog -PathType Leaf)) { throw "Player produced no map smoke log for $mapId." }
            $complete = $false; $navLines = @(); $environmentLines = @(); $warmupLines = @()
            foreach ($line in (Get-Content -LiteralPath $mapLog)) {
                if ($line.Contains('SHOOTER_FAILURE')) { throw "Player reported SHOOTER_FAILURE loading $mapId." }
                if ($line.StartsWith('SHOOTER_BENCHMARK_COMPLETE ')) { $complete = $true }
                if ($line.StartsWith("SHOOTER_LOAD_PHASE phase=navmesh-install map=$mapId ")) { $navLines += $line }
                if ($line.StartsWith("SHOOTER_MAP_ENVIRONMENT map=$mapId ")) { $environmentLines += $line }
                if ($line.StartsWith("SHOOTER_LOAD_PHASE phase=shader-warmup map=$mapId ")) { $warmupLines += $line }
            }
            if (!$complete) { throw "Map smoke for $mapId did not complete its diagnostic run." }
            if (!$navLines.Count) { throw "Map smoke for $mapId has no NavMesh install line." }
            $navMs = @()
            foreach ($line in $navLines) {
                if ($line -cnotmatch ('^SHOOTER_LOAD_PHASE phase=navmesh-install map=' + [regex]::Escape($mapId) + ' polygons=[0-9]+ source=(prebuilt|runtime reason=\S+) ms=([0-9]+(\.[0-9]+)?)$')) { throw "Malformed NavMesh install line for ${mapId}: $line" }
                if ($requirePrebuilt -and $Matches[1] -cne 'prebuilt') { throw "Map $mapId fell back to the runtime NavMesh build ($($Matches[1])) although the cache ships nav-install." }
                $navMs += [double]$Matches[2]
            }
            if (!$environmentLines.Count) { throw "Map smoke for $mapId has no map environment line." }
            foreach ($line in $environmentLines) {
                if ($line -cnotmatch ('^SHOOTER_MAP_ENVIRONMENT map=' + [regex]::Escape($mapId) + ' sky=licensed surfaces=licensed probes=[1-9][0-9]* realtimeProbes=on fog=Linear$')) { throw "Map $mapId environment is not the product setup: $line" }
            }
            # ADR-151: the map's shader programs are built at load, not on the first playing frame.
            if ($warmupLines.Count -ne 1 -or $warmupLines[0] -cnotmatch ('^SHOOTER_LOAD_PHASE phase=shader-warmup map=' + [regex]::Escape($mapId) + ' materials=([1-9][0-9]*) ms=([0-9]+(\.[0-9]+)?)$')) { throw "Map $mapId has no single shader warm-up line with materials." }
            $warmup = [ordered]@{ materials = [int]$Matches[1]; ms = [double]$Matches[2] }
            $mapReports += [ordered]@{ mapId = $mapId; workload = $maps[$mapId]; navInstallMs = $navMs; navSource = $(if ($requirePrebuilt) { 'prebuilt' } else { 'any' }); shaderWarmup = $warmup }
        }
        $run.Report['mapCacheRoot'] = $cache
        $run.Report['requirePrebuiltNav'] = $requirePrebuilt
        $run.Report['mapLoads'] = $mapReports
    }
    if ($manifest.target -eq 'Server') {
        foreach ($assembly in @('Shooter.Presentation.dll','Shooter.Bootstrap.Client.dll')) {
            if (Test-Path -LiteralPath (Join-Path $buildRoot "player/Shooter_Data/Managed/$assembly")) { throw "Server includes client assembly: $assembly" }
        }
        if (@($manifest.graphicsSourceAssets).Count) { throw 'Server build manifest contains graphics payloads.' }
    }
    $run.Report['buildManifestSha256'] = Get-ShooterHash (Join-Path $buildRoot 'build-manifest.json')
    $run.Report.result = 'PASS'
}
catch { $run.Report.error = $_.Exception.Message; Write-Warning $run.Report.error }
finally { Save-ShooterRun $run }
if ($run.Report.result -ne 'PASS') { exit 1 }
