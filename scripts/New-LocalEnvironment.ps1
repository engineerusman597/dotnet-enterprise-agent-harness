#requires -Version 7.2
$ErrorActionPreference = 'Stop'
$destination = Join-Path $PSScriptRoot '../.env'
function New-DevelopmentPassword {
    $bytes = [byte[]]::new(32)
    [Security.Cryptography.RandomNumberGenerator]::Fill($bytes)
    return 'Local9-' + [Convert]::ToHexString($bytes)
}

# CreateNew keeps existing credentials intact, including during concurrent setup.
$settings = (Get-Content -Raw (Join-Path $PSScriptRoot '../.env.example')).
    Replace("MSSQL_SA_PASSWORD=", "MSSQL_SA_PASSWORD=$(New-DevelopmentPassword)").
    Replace("HARNESS_PROBE_PASSWORD=", "HARNESS_PROBE_PASSWORD=$(New-DevelopmentPassword)")
$stream = [IO.File]::Open($destination, [IO.FileMode]::CreateNew)
try {
    $data = [Text.Encoding]::UTF8.GetBytes($settings)
    $stream.Write($data, 0, $data.Length)
} finally {
    $stream.Dispose()
}
Write-Host 'Created .env with local development credentials.'
