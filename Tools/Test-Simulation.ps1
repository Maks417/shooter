[CmdletBinding()]
param(
    [switch]$Offline,
    # Set by Tools/Test-All.ps1 after its single locked restore (with the NuGet advisory check) and solution build:
    # skip this wrapper's own restore and build and test the prebuilt binaries.
    [switch]$NoBuild,
    # Set by Tools/Test-All.ps1, which runs the lock verifiers once for all suites: skip this wrapper's own lock
    # checks and source-tree hash.
    [switch]$SkipIdentityChecks,
    # Inner-loop run: leaves out tests tagged [Trait("Speed", "Slow")]. Not a gate; the report records quick = true.
    [switch]$Quick,
    [ValidateRange(30, 3600)][int]$TimeoutSeconds = 180
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'TestResults.ps1')
$repoRoot = Split-Path -Parent $PSScriptRoot
$sourceCommit = (& git -C $repoRoot rev-parse HEAD).Trim()
if ($LASTEXITCODE -ne 0) { throw 'Cannot determine source commit.' }
$runId = [DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ') + '-' + [Guid]::NewGuid().ToString('N').Substring(0, 8)
# Quick runs get their own prefix so they never prune a full run's evidence.
$runPrefix = if ($Quick) { 'test-simulation-quick' } else { 'test-simulation' }
$reportDirectory = Join-Path $repoRoot "Artifacts/m2-combat-harness/$sourceCommit/$runPrefix-$runId"
$null = New-Item -ItemType Directory -Path $reportDirectory
$dotnet = (Get-Command dotnet -ErrorAction Stop).Source
$projectPath = Join-Path $repoRoot 'Tools/Simulation.Tests/Shooter.Simulation.Tests.csproj'
$report = [ordered]@{
    schemaVersion = 1
    contractVersion = 'C0-v1'
    fixtureVersion = 'specification-v1.1'
    milestone = 'M2'
    sourceCommit = $sourceCommit
    sourceDirty = [bool](& git -C $repoRoot status --porcelain)
    offlineRestore = [bool]$Offline
    nugetAdvisoryCheck = $(if ($Offline) { 'PendingNetwork: offline restore disables advisory lookup' } else { 'RequestedDuringRestore' })
    dotnetSdk = $null
    result = 'FAIL'
    scope = 'Pure M2 motor/combat/pose/view/harness tests. No Unity player or hardware acceptance.'
    testCount = 0
    executedTestCount = 0
    failedTestCount = 0
    skippedTestCount = 0
    failure = $null
}
function Invoke-CheckedProcess([string]$Name, [string[]]$ProcessArguments) {
    Invoke-ShooterCheckedProcess -Name $Name -Executable $dotnet -ProcessArguments $ProcessArguments -ReportDirectory $reportDirectory -Report $report -WorkingDirectory $repoRoot -TimeoutSeconds $TimeoutSeconds
}
try {
    Write-Host "M2 simulation report: $reportDirectory"
    if (!$SkipIdentityChecks) {
        & python (Join-Path $PSScriptRoot 'verify_contract_lock.py') | Out-Host
        if ($LASTEXITCODE -ne 0) { throw 'Frozen C0 identity check failed.' }
    }
    $report.dotnetSdk = (Invoke-CheckedProcess 'sdk' @('--version')).Trim()
    $expectedSdk = (Get-Content -LiteralPath (Join-Path $repoRoot 'global.json') -Raw | ConvertFrom-Json).sdk.version
    if ($report.dotnetSdk -ne $expectedSdk) { throw "Expected SDK $expectedSdk; got $($report.dotnetSdk)" }
    if ($NoBuild) { $report.nugetAdvisoryCheck = 'CoveredBy Test-All restore'; $report['prebuilt'] = $true }
    else {
        $restoreArguments = Get-ShooterRestoreArguments $projectPath ([bool]$Offline)
        $null = Invoke-CheckedProcess 'restore' $restoreArguments
        if (!$Offline) { $report.nugetAdvisoryCheck = 'CompletedDuringRestore: all dependency levels' }
    }
    $quickFilter = if ($Quick) { $report['quick'] = $true; @('--filter', 'Speed!=Slow') } else { @() }
    $buildMode = if ($NoBuild) { @('--no-build') } else { @() }
    $null = Invoke-CheckedProcess 'tests' (@('test', $projectPath, '--no-restore', '--configuration', 'Release', '--logger', 'trx;LogFileName=simulation.trx', '--results-directory', $reportDirectory) + $buildMode + $quickFilter)
    $trxPath = Join-Path $reportDirectory 'simulation.trx'
    $summary = Get-StrictTrxSummary -Path $trxPath -SuiteName 'Simulation'
    $report.testCount = $summary.Total
    $report.executedTestCount = $summary.Executed
    $report.failedTestCount = $summary.Failed
    $report.skippedTestCount = $summary.Skipped
    $report.result = 'PASS'
}
catch { $report.failure = $_.Exception.Message; Write-Warning $report.failure }
finally {
    $report | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $reportDirectory 'run.json') -Encoding utf8NoBOM
}
if ($report.result -ne 'PASS') { exit 1 }
Complete-ShooterReportRun $reportDirectory $runPrefix
Write-Host "PASS: $($report.testCount) M2 simulation tests. Evidence: $reportDirectory"
