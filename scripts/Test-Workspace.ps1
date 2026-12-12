#requires -Version 7.2
$ErrorActionPreference = 'Stop'
$settings = ConvertFrom-StringData ((Get-Content (Join-Path $PSScriptRoot '../.env') | Where-Object { $_ -match '^[A-Z0-9_]+=' }) -join [char]10)
$pages = @{
    '/playground' = 'Ask about your commerce data'
    '/catalog' = 'CustomerId'
    '/tools' = 'execute_readonly_query'
    '/changes' = 'Catalog revisions'
    '/settings' = 'Provider configuration'
    '/traces' = 'Recent runs'
}
foreach ($path in $pages.Keys) {
    $page = Invoke-WebRequest -NoProxy -Uri "http://127.0.0.1:$($settings.WEB_PORT)$path"
    $expected = $pages[$path]
    if (!$page.Content.Contains($expected) -or $page.Content.Contains('Workspace request failed')) { throw "Unexpected page at $path" }
    foreach ($secret in @($settings.HARNESS_TENANT1_TOKEN,$settings.HARNESS_TENANT2_TOKEN)) {
        if ($page.Content.Contains($secret)) { throw 'Server credential rendered in HTML.' }
    }
}
Write-Host 'Verified six workspace pages and server-only credential handling.'
