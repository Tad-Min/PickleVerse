param([switch]$InstallAiDependencies)

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$testRoot = Join-Path $repo 'artifacts/testing'
$credentials = Join-Path $testRoot 'test.env'
$composeFile = Join-Path $repo 'docker-compose.testing.yml'
$venv = Join-Path $testRoot '.venv'
$testPython = Join-Path $venv 'Scripts/python.exe'

New-Item -ItemType Directory -Path $testRoot -Force | Out-Null
if (-not (Test-Path -LiteralPath $credentials)) {
    $random = [Security.Cryptography.RandomNumberGenerator]::Create()
    try {
        $passwordBytes = New-Object byte[] 24
        $random.GetBytes($passwordBytes)
        $password = [BitConverter]::ToString($passwordBytes).Replace('-', '')
        $stream = [IO.File]::Open($credentials, [IO.FileMode]::CreateNew)
        try {
            $entry = [Text.Encoding]::ASCII.GetBytes("PKV_TEST_DB_PASSWORD=$password`n")
            $stream.Write($entry, 0, $entry.Length)
        } finally {
            $stream.Dispose()
        }
    } finally {
        $random.Dispose()
    }
}

$entry = Get-Content -LiteralPath $credentials -Raw
if ($entry -notmatch '\APKV_TEST_DB_PASSWORD=([0-9A-F]{48})\s*\z') {
    throw 'The local test credential file has an invalid format.'
}
$password = $Matches[1]
$previousPassword = $env:PKV_TEST_DB_PASSWORD
try {
    $env:PKV_TEST_DB_PASSWORD = $null
    & docker compose --project-name pickleverse-testing --env-file $credentials -f $composeFile up --wait --wait-timeout 120
    if ($LASTEXITCODE -ne 0) { throw 'The local PostgreSQL and Redis test services did not start.' }
} finally {
    $env:PKV_TEST_DB_PASSWORD = $previousPassword
}

if (-not (Test-Path -LiteralPath $testPython)) {
    & py -3.12 -m venv $venv
    if ($LASTEXITCODE -ne 0) { throw 'Python 3.12 could not create the local test virtual environment.' }
}
if ($InstallAiDependencies) {
    & $testPython -m pip install -r (Join-Path $repo 'src/AiService/requirements-dev.txt')
    if ($LASTEXITCODE -ne 0) { throw 'The AI test dependencies could not be installed.' }
}

$env:PKV_TEST_POSTGRES = "Host=127.0.0.1;Port=15433;Database=pickleverse_testing;Username=pickleverse_test;Password=$password;GSS Encryption Mode=Disable;Maximum Pool Size=40"
$env:PKV_TEST_REDIS = '127.0.0.1:16380,abortConnect=false'
Write-Output "The local test environment is ready. Python: $testPython"
