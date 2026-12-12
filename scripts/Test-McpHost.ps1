#requires -Version 7.2
param([ValidateSet('Release','Debug')] [string] $Configuration = 'Release', [switch] $Commerce)
$ErrorActionPreference = 'Stop'
$assembly = Resolve-Path (Join-Path $PSScriptRoot "../src/AgentHarness.McpServer/bin/$Configuration/net10.0/AgentHarness.McpServer.dll")
$start = [Diagnostics.ProcessStartInfo]::new('dotnet')
$start.ArgumentList.Add($assembly.Path)
$start.UseShellExecute = $false
$start.RedirectStandardInput = $true
$start.RedirectStandardOutput = $true
if ($Commerce) {
    $settings = Get-Content (Join-Path $PSScriptRoot '../.env') | Where-Object { $_ -match '^[A-Z0-9_]+=' } | ConvertFrom-StringData
    $sqlPort = $settings.SQL_PORT
    $password = $settings.HARNESS_TENANT1_PASSWORD
    if (!$sqlPort -or !$password) { throw 'Generate the local environment and start Compose first.' }
    $connection = "Server=127.0.0.1,$sqlPort;User ID=harness_tenant1;Password=$password;TrustServerCertificate=true;Connect Timeout=4"
    $start.Environment['Tools__Source'] = "$connection;Database=HarnessCommerce"
    $start.Environment['Tools__Store'] = "$connection;Database=HarnessMetadata"
}
$process = [Diagnostics.Process]::Start($start)
function Send-Frame($frame) {
    $process.StandardInput.WriteLine(($frame | ConvertTo-Json -Compress -Depth 8))
    $process.StandardInput.Flush()
}
function Read-Reply([int] $id) {
    $line = $process.StandardOutput.ReadLineAsync().WaitAsync([TimeSpan]::FromSeconds(15)).GetAwaiter().GetResult()
    if (!$line) { throw 'MCP host closed stdout.' }
    $frame = $line | ConvertFrom-Json
    if ($frame.id -ne $id -or $frame.error) { throw "Unexpected MCP response to request $id." }
    return $frame.result
}
try {
    Send-Frame @{ jsonrpc='2.0'; id=1; method='initialize'; params=@{
        protocolVersion='2025-11-25'; capabilities=@{}; clientInfo=@{ name='foundation-smoke'; version='1.0' }
    } }
    $hello = Read-Reply 1
    if (!$hello.serverInfo.name -or !$hello.capabilities.tools) { throw 'Missing MCP host or tools capability.' }
    Send-Frame @{ jsonrpc='2.0'; method='notifications/initialized' }
    Send-Frame @{ jsonrpc='2.0'; id=2; method='tools/list'; params=@{} }
    $catalog = Read-Reply 2
    $expected = if ($Commerce) { 9 } else { 1 }
    if ($catalog.tools.Count -ne $expected -or 'host_info' -notin $catalog.tools.name) { throw 'Unexpected tool catalog.' }
    Send-Frame @{ jsonrpc='2.0'; id=3; method='tools/call'; params=@{ name='host_info'; arguments=@{} } }
    $reply = Read-Reply 3
    if ($reply.isError -or $reply.content[0].text -ne 'Enterprise AI Agent Harness / M7') { throw 'Unexpected tool output.' }
    if ($Commerce) {
        Send-Frame @{ jsonrpc='2.0'; id=4; method='tools/call'; params=@{ name='execute_readonly_query'; arguments=@{
            sql='SELECT * FROM report.MonthlyCashflow'; month='2026-11'; limit=1
        } } }
        $result = (Read-Reply 4).structuredContent
        if ($result.status -ne 'ok' -or $result.data.rows[0].captured -ne 130) { throw 'Incorrect tenant report.' }
        Send-Frame @{ jsonrpc='2.0'; id=5; method='tools/call'; params=@{ name='find_relationships'; arguments=@{ entity='[dbo].[Orders]' } } }
        $edges = (Read-Reply 5).structuredContent
        if ($edges.status -ne 'ok' -or 'FK_Orders_Customers' -notin $edges.data.key.name) { throw 'Missing catalog relationship.' }
        Write-Host 'Verified reporting and relationship tools through MCP.'
    }
    Write-Host "MCP $($hello.protocolVersion) initialized, discovered host_info and verified its response."
} finally {
    $process.StandardInput.Close()
    if (!$process.WaitForExit(5000)) { $process.Kill($true); $process.WaitForExit() }
    $process.Dispose()
}
