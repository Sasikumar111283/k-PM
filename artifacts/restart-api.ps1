$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path

$process = Get-CimInstance Win32_Process -Filter "Name='dotnet.exe'" | Where-Object { $_.CommandLine -like '*dotnet.exe*run --project*PropelIQ.Api*' } | Select-Object -First 1
if ($null -ne $process) {
	Stop-Process -Id $process.ProcessId -Force
}

Start-Process -FilePath 'C:\Program Files\dotnet\dotnet.exe' -ArgumentList @('run','--project','src/PropelIQ.Api') -WorkingDirectory $repoRoot -WindowStyle Hidden