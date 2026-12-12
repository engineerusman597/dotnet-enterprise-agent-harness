#requires -Version 7.2
$ErrorActionPreference = 'Stop'
$settings = ConvertFrom-StringData ((Get-Content (Join-Path $PSScriptRoot '../.env') | Where-Object { $_ -match '^[A-Z0-9_]+=' }) -join [char]10)
$root = "http://127.0.0.1:$($settings.API_PORT)/api/v1/agent"
foreach ($tenant in 1,2) {
    $headers = @{ Authorization = 'Bearer ' + $settings["HARNESS_TENANT${tenant}_TOKEN"] }
    $result = Invoke-RestMethod -NoProxy -Uri "$root/knowledge?query=returns%20policy" -Headers $headers
    if ("$tenant/returns.md" -notin $result.source -or "$((3-$tenant))/returns.md" -in $result.source) { throw 'Tenant source mismatch.' }
    $run = Invoke-RestMethod -NoProxy -Method Post -Uri "$root/runs" -Headers $headers -ContentType application/json -Body '{"prompt":"What is the returns policy?"}'
    if ($run.result.status -ne 'completed' -or !$run.result.answer.Contains("$tenant/returns.md")) { throw 'Expected a cited RAG response.' }
}
Write-Host 'Verified isolated knowledge retrieval and cited answers for both tenants.'
