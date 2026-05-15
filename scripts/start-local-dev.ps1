Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$apiPath = Join-Path $repoRoot 'src\PropelIQ.Api'
$uiPath = Join-Path $repoRoot 'app'

if (-not (Test-Path -LiteralPath $apiPath)) {
    throw "Backend path not found: $apiPath"
}

if (-not (Test-Path -LiteralPath $uiPath)) {
    throw "Frontend path not found: $uiPath"
}

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw 'dotnet SDK is not available on PATH.'
}

if (-not (Get-Command npm.cmd -ErrorAction SilentlyContinue)) {
    throw 'npm is not available on PATH.'
}

$apiCommand = "Set-Location -LiteralPath '$apiPath'; dotnet run"
$uiCommand = "Set-Location -LiteralPath '$uiPath'; & npm.cmd run dev"

Start-Process -FilePath 'powershell.exe' -WorkingDirectory $apiPath -ArgumentList '-NoExit', '-Command', $apiCommand | Out-Null
Start-Process -FilePath 'powershell.exe' -WorkingDirectory $uiPath -ArgumentList '-NoExit', '-Command', $uiCommand | Out-Null

Write-Host 'Started local development services in separate PowerShell windows.'
Write-Host 'API: http://localhost:5194'
Write-Host 'UI:  http://localhost:5173'