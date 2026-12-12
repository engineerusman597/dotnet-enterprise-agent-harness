#requires -Version 7.2
$ErrorActionPreference = 'Stop'
$destination = Join-Path $PSScriptRoot '../.env'
$stream = [IO.File]::Open($destination, [IO.FileMode]::OpenOrCreate, [IO.FileAccess]::ReadWrite, [IO.FileShare]::None)
try {
    $reader = [IO.StreamReader]::new($stream, [Text.Encoding]::UTF8, $true, 1024, $true)
    try { $existing = $reader.ReadToEnd() } finally { $reader.Dispose() }
    $lines = foreach ($line in (Get-Content (Join-Path $PSScriptRoot '../.env.example'))) {
        if ($line -notmatch '^([A-Z0-9_]+)=(.*)$') { continue }
        $name = $Matches[1]
        $value = $Matches[2]
        if ($existing -match "(?m)^$name=") { continue }
        if ($name.EndsWith('_PASSWORD') -or $name.EndsWith('_TOKEN')) {
            $bytes = [byte[]]::new(32)
            [Security.Cryptography.RandomNumberGenerator]::Fill($bytes)
            $value = 'Local9-' + [Convert]::ToHexString($bytes)
        }
        "$name=$value"
    }
    if ($lines) {
        $prefix = if ($existing -and !$existing.EndsWith([char]10)) { [char]10 } else { '' }
        $data = [Text.Encoding]::UTF8.GetBytes($prefix + ($lines -join [char]10) + [char]10)
        $stream.Write($data, 0, $data.Length)
    }
} finally {
    $stream.Dispose()
}
Write-Host 'Local environment is ready.'
