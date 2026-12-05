#requires -Version 7.0
<#
.SYNOPSIS
Downloads the pinned official Z80 SingleStepTests vectors outside the repository.
.EXAMPLE
./scripts/Get-SingleStepVectors.ps1
.EXAMPLE
./scripts/Get-SingleStepVectors.ps1 -Destination C:/Temp/z80-vectors -ThrottleLimit 4
#>
[CmdletBinding()]
param(
    [string] $Destination,
    [ValidateRange(1, 16)]
    [int] $ThrottleLimit = 6
)

$ErrorActionPreference = 'Stop'
$manifestPath = Join-Path $PSScriptRoot 'SingleStepVectors.manifest.json'
$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
$revision = $manifest.commit
if (-not $Destination) {
    $Destination = Join-Path ([IO.Path]::GetTempPath()) "sms-z80-v1-$($revision.Substring(0, 12))"
}
$destinationPath = [IO.Path]::GetFullPath($Destination)
$repositoryPath = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$repositoryPrefix = $repositoryPath.TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
if ($destinationPath.Equals($repositoryPath, [StringComparison]::OrdinalIgnoreCase) -or
    $destinationPath.StartsWith($repositoryPrefix, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Choose a destination outside this repository; the complete corpus occupies about 1.3 GiB.'
}
[IO.Directory]::CreateDirectory($destinationPath) | Out-Null

$expectedBytes = ($manifest.files | Measure-Object -Property size -Sum).Sum
$drive = [IO.DriveInfo]::new([IO.Path]::GetPathRoot($destinationPath))
if ($drive.IsReady -and $drive.AvailableFreeSpace -lt $expectedBytes) {
    throw "Insufficient free space: allow $expectedBytes bytes for the complete corpus."
}
$baseUri = "https://raw.githubusercontent.com/SingleStepTests/z80/$revision/"
Write-Host "Downloading $($manifest.files.Count - 2) vector files from revision $revision."

$results = @($manifest.files | ForEach-Object -ThrottleLimit $ThrottleLimit -Parallel {
    $ErrorActionPreference = 'Stop'
    $entry = $_
    if ($entry.path -notmatch '^v1/[0-9a-f_ ]+\.json$|^(README\.MD|LICENSE)$') {
        throw "Unexpected manifest path: $($entry.path)"
    }
    $path = Join-Path $using:destinationPath $entry.path
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($path)) | Out-Null

    function Test-Blob([byte[]] $Bytes) {
        if ($Bytes.Length -ne $entry.size) { return $false }
        $hash = [Security.Cryptography.IncrementalHash]::CreateHash([Security.Cryptography.HashAlgorithmName]::SHA1)
        try {
            $hash.AppendData([Text.Encoding]::UTF8.GetBytes("blob $($Bytes.Length)`0"))
            $hash.AppendData($Bytes)
            return [Convert]::ToHexString($hash.GetHashAndReset()).Equals($entry.sha, [StringComparison]::OrdinalIgnoreCase)
        }
        finally { $hash.Dispose() }
    }

    if ([IO.File]::Exists($path) -and (Test-Blob ([IO.File]::ReadAllBytes($path)))) {
        [pscustomobject]@{ Path = $entry.path; Cached = $true; Success = $true }
        return
    }
    $uri = $using:baseUri + (($entry.path.Split('/') | ForEach-Object { [Uri]::EscapeDataString($_) }) -join '/')
    $client = [Net.Http.HttpClient]::new()
    $client.Timeout = [TimeSpan]::FromSeconds(60)
    try {
        for ($attempt = 0; $attempt -lt 5; $attempt++) {
            try {
                $bytes = $client.GetByteArrayAsync($uri).GetAwaiter().GetResult()
                if (-not (Test-Blob $bytes)) { throw "Size or Git blob SHA-1 mismatch: $($entry.path)" }
                [IO.File]::WriteAllBytes($path, $bytes)
                [pscustomobject]@{ Path = $entry.path; Cached = $false; Success = $true }
                break
            }
            catch {
                if ($attempt -eq 4) { throw }
                Start-Sleep -Seconds ([Math]::Pow(2, $attempt))
            }
        }
    }
    finally { $client.Dispose() }
})
if ($results.Count -ne $manifest.files.Count) {
    throw 'Some files could not be downloaded. Run the script again to retry; verified files are reused.'
}
$cached = @($results | Where-Object Cached).Count
Copy-Item -LiteralPath $manifestPath -Destination (Join-Path $destinationPath 'manifest.json')
Write-Host "Verified $($results.Count) files ($cached already present), including README.MD and LICENSE."
Write-Host "Vectors: $(Join-Path $destinationPath 'v1')"
Write-Host "Run: dotnet run --project Sms.Cpu.Tests.Cli -c Release -- `"$(Join-Path $destinationPath 'v1')`""
