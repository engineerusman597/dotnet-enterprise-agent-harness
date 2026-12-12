#requires -Version 7.2
param([ValidateSet('Release','Debug')] [string] $Configuration = 'Release')
$ErrorActionPreference = 'Stop'
$assembly = Resolve-Path (Join-Path $PSScriptRoot "../src/AgentHarness.McpServer/bin/$Configuration/net10.0/AgentHarness.McpServer.dll")
$start = [Diagnostics.ProcessStartInfo]::new('dotnet')
$start.ArgumentList.Add($assembly.Path)
$start.UseShellExecute = $false
$start.RedirectStandardInput = $true
$start.RedirectStandardOutput = $true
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
    if ($catalog.tools.Count -ne 1 -or $catalog.tools[0].name -ne 'host_info') { throw 'Unexpected tool catalog.' }
    Send-Frame @{ jsonrpc='2.0'; id=3; method='tools/call'; params=@{ name='host_info'; arguments=@{} } }
    $reply = Read-Reply 3
    if ($reply.isError -or $reply.content[0].text -ne 'Enterprise AI Agent Harness / M1') { throw 'Unexpected tool output.' }
    Write-Host "MCP $($hello.protocolVersion) initialized, discovered host_info and verified its response."
} finally {
    $process.StandardInput.Close()
    if (!$process.WaitForExit(5000)) { $process.Kill($true); $process.WaitForExit() }
    $process.Dispose()
}
