#requires -Version 7.0
param(
    [Parameter(Mandatory)][string]$BeforeRunner,
    [Parameter(Mandatory)][string]$AfterRunner,
    [string[]]$Roms = @(),
    [ValidateRange(3, 100)][int]$Runs = 7,
    [ValidateRange(0, 1000000000)][long]$IndexedWarmup = 10000000,
    [ValidateRange(0, 1000000)][int]$VideoWarmup = 6000,
    [ValidateRange(0, 1000000)][int]$RomWarmup = 1200,
    [ValidateRange(-1, 62)][int]$Processor = -1,
    [ValidateSet('indexed', 'video', 'rom')][string[]]$Workloads = @('indexed', 'video', 'rom'),
    [switch]$DisableTiering,
    [string]$OutputDirectory = (Join-Path $env:TEMP ('sms-performance-results-' + (Get-Date -Format 'yyyyMMdd-HHmmss')))
)

$ErrorActionPreference = 'Stop'
$BeforeRunner = (Resolve-Path -LiteralPath $BeforeRunner).Path
$AfterRunner = (Resolve-Path -LiteralPath $AfterRunner).Path
if ($Processor -ge 0 -and (-not $IsWindows -or $Processor -ge [Environment]::ProcessorCount)) {
    throw 'Processor pinning requires Windows and an available logical processor.'
}
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$cases = @(
    @{ Name = 'indexed'; Arguments = @('indexed', '--warmup', "$IndexedWarmup") },
    @{ Name = 'video'; Arguments = @('video', '--warmup', "$VideoWarmup") }
)
for ($index = 0; $index -lt $Roms.Count; $index++) {
    $rom = (Resolve-Path -LiteralPath $Roms[$index]).Path
    $cases += @{ Name = ('rom-' + $index); Arguments = @('rom', '--rom', $rom, '--warmup', "$RomWarmup") }
}
$cases = @($cases | Where-Object { $_.Arguments[0] -in $Workloads })

function Get-Median([double[]]$Values) {
    $sorted = @($Values | Sort-Object)
    $middle = [int][Math]::Floor($sorted.Count / 2)
    if ($sorted.Count % 2) { return $sorted[$middle] }
    return ($sorted[$middle - 1] + $sorted[$middle]) / 2
}

$summary = foreach ($case in $cases) {
    $timings = @{ before = @(); after = @() }
    $expected = $null
    for ($run = 0; $run -lt $Runs; $run++) {
        $order = if ($run % 2) { @('after', 'before') } else { @('before', 'after') }
        foreach ($variant in $order) {
            $runner = if ($variant -eq 'before') { $BeforeRunner } else { $AfterRunner }
            $arguments = $case.Arguments
            $start = [Diagnostics.ProcessStartInfo]::new('dotnet')
            $start.UseShellExecute = $false
            $start.CreateNoWindow = $true
            $start.RedirectStandardOutput = $true
            $start.RedirectStandardError = $true
            if ($DisableTiering) { $start.Environment['DOTNET_TieredCompilation'] = '0' }
            foreach ($argument in (@($runner) + $arguments + @('--label', $variant))) {
                $start.ArgumentList.Add($argument)
            }
            $process = [Diagnostics.Process]::Start($start)
            try {
                if ($Processor -ge 0) { $process.ProcessorAffinity = [IntPtr]([long]1 -shl $Processor) }
                $stdout = $process.StandardOutput.ReadToEndAsync()
                $stderr = $process.StandardError.ReadToEndAsync()
                $process.WaitForExit()
                $json = $stdout.GetAwaiter().GetResult()
                $errorText = $stderr.GetAwaiter().GetResult()
                if ($process.ExitCode) { throw "Benchmark failed: $($case.Name), $variant, run $run. $errorText" }
            } finally {
                if (-not $process.HasExited) {
                    $process.Kill($true)
                    $process.WaitForExit()
                }
                $process.Dispose()
            }
            $json | Set-Content -LiteralPath (Join-Path $OutputDirectory "$($case.Name)-$variant-$run.json")
            $result = $json | ConvertFrom-Json
            $identity = @($result.units, $result.warmupUnits, $result.cpuCycles,
                $result.audioSamples, $result.romSha256, $result.checksums.checksum) | ConvertTo-Json -Compress
            if ($null -eq $expected) { $expected = $identity }
            if ($identity -ne $expected) { throw "Output or workload mismatch: $($case.Name), $variant, run $run." }
            $timings[$variant] += [double]$result.elapsedMs
        }
        Write-Host "$($case.Name): completed pair $($run + 1)/$Runs"
    }
    $beforeMedian = Get-Median $timings.before
    $afterMedian = Get-Median $timings.after
    [ordered]@{
        workload = $case.Name
        runsPerVariant = $Runs
        logicalProcessor = $Processor
        tieringDisabled = $DisableTiering.IsPresent
        units = $result.units
        unit = $result.unit
        warmupUnits = $result.warmupUnits
        beforeMedianMs = $beforeMedian
        afterMedianMs = $afterMedian
        timeReductionPercent = (1 - $afterMedian / $beforeMedian) * 100
        beforeMs = $timings.before
        afterMs = $timings.after
        outputsMatch = $true
        checksum = $result.checksums.checksum
        romSha256 = $result.romSha256
    }
}
$summary | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $OutputDirectory 'summary.json')
$summary | ForEach-Object {
    '{0}: {1:F2} -> {2:F2} ms (time reduction: {3:F1}%)' -f $_.workload, $_.beforeMedianMs, $_.afterMedianMs, $_.timeReductionPercent
}
