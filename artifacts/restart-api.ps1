$process = Get-CimInstance Win32_Process -Filter "Name='dotnet.exe'" | Where-Object { $_.CommandLine -like '*dotnet.exe*run --project src/PropelIQ.Api*' } | Select-Object -First 1
if ($null -eq $process) { throw 'API process not found.' }
Stop-Process -Id $process.ProcessId -Force
Start-Process -FilePath 'C:\Program Files\dotnet\dotnet.exe' -ArgumentList @('run','--project','src/PropelIQ.Api') -WorkingDirectory (Get-Location).Path -WindowStyle Hidden