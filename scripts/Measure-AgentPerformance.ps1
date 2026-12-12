#requires -Version 7.2
[CmdletBinding()]
param([ValidateRange(3, 100)][int]$Samples = 10)
$ErrorActionPreference = 'Stop'
$settings = ConvertFrom-StringData ((Get-Content (Join-Path $PSScriptRoot '../.env') | Where-Object { $_ -match '^[A-Z0-9_]+=' }) -join [char]10)
$root = "http://127.0.0.1:$($settings.API_PORT)"
$headers = @{ Authorization = "Bearer $($settings.HARNESS_TENANT1_TOKEN)" }
$agent = "$root/api/v1/agent"
$provider = Invoke-RestMethod -NoProxy -Uri "$agent/settings" -Headers $headers
if ($provider.provider -ne 'Deterministic mock') { throw 'This benchmark requires the local deterministic provider.' }

$scenarios = [ordered]@{
    Readiness = {
        if ((Invoke-RestMethod -NoProxy "$root/health/ready") -ne 'Healthy') { throw 'Source unavailable.' }
    }
    Knowledge = {
        $passages = Invoke-RestMethod -NoProxy "$agent/knowledge?query=returns%20policy" -Headers $headers
        if ('1/returns.md' -notin $passages.source) { throw 'Missing benchmark source.' }
    }
    RefundRun = {
        $run = Invoke-RestMethod -NoProxy -Method Post "$agent/runs" -Headers $headers -ContentType application/json -Body '{"prompt":"What was the refund rate in 2026-11?"}'
        if ($run.result.status -ne 'completed' -or !$run.result.answer.Contains('15.38')) { throw 'Invalid benchmark answer.' }
    }
}
foreach ($name in $scenarios.Keys) {
    $operation = $scenarios[$name]
    & $operation
    $milliseconds = foreach ($i in 1..$Samples) {
        $clock = [Diagnostics.Stopwatch]::StartNew()
        & $operation
        $clock.Stop()
        $clock.Elapsed.TotalMilliseconds
    }
    $sorted = @($milliseconds | Sort-Object)
    [pscustomobject]@{
        Scenario = $name
        Samples = $Samples
        P50ms = [Math]::Round($sorted[[Math]::Ceiling(0.50 * $Samples) - 1], 1)
        P95ms = [Math]::Round($sorted[[Math]::Ceiling(0.95 * $Samples) - 1], 1)
    }
}
