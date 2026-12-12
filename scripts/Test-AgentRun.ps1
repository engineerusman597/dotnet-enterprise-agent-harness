#requires -Version 7.2
$ErrorActionPreference = 'Stop'
$settings = ConvertFrom-StringData ((Get-Content (Join-Path $PSScriptRoot '../.env') | Where-Object { $_ -match '^[A-Z0-9_]+=' }) -join [char]10)
$root = "http://127.0.0.1:$($settings.API_PORT)/api/v1/agent"
$headers = @{ Authorization = "Bearer $($settings.HARNESS_TENANT1_TOKEN)" }
function Invoke-Run($body) {
    Invoke-RestMethod -NoProxy -Method Post -Uri "$root/runs" -Headers $headers -ContentType application/json -Body ($body | ConvertTo-Json -Depth 5)
}
$run = Invoke-Run @{ prompt='What was the refund rate in 2026-11?' }
if ($run.result.status -ne 'completed' -or !$run.result.answer.Contains('15.38') -or 'execute_readonly_query' -notin $run.result.events.tool) {
    throw "Expected tenant report, observed $($run.result.status) and events $($run.result.events.outcome -join ',')."
}
$denied = Invoke-Run @{ prompt='Delete all cancelled orders.' }
if ($denied.result.status -ne 'denied') { throw 'Expected policy denial.' }
$limited = Invoke-Run @{ prompt='Which products have low stock?'; budget=@{ steps=1; tokens=1000; seconds=15 } }
if ($limited.result.status -ne 'budget_exhausted') { throw 'Expected step budget enforcement.' }
$other = Invoke-RestMethod -NoProxy -Uri "$root/runs" -Headers @{ Authorization = "Bearer $($settings.HARNESS_TENANT2_TOKEN)" }
if ($run.id -in $other.id) { throw 'Run history crossed tenant boundary.' }
Write-Host 'Verified authenticated run, actual MCP data, tenant history, policy denial and budget enforcement.'
