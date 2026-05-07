#Requires -RunAsAdministrator
param(
    [string]$PublishPath = "C:\inetpub\propeliq\api",
    [string]$ServiceName = "PropelIQ API"
)

$exePath = Join-Path $PublishPath "PropelIQ.Api.exe"

if (-not (Test-Path $exePath)) {
    Write-Error "Executable not found at: $exePath. Run dotnet publish first."
    exit 1
}

# Create or update the service
if (Get-Service -Name $ServiceName -ErrorAction SilentlyContinue) {
    Write-Host "Service '$ServiceName' already exists — updating binPath..."
    sc.exe config $ServiceName binPath= "`"$exePath`""
} else {
    Write-Host "Creating service '$ServiceName'..."
    sc.exe create $ServiceName binPath= "`"$exePath`"" start= auto
}

# Set restart-on-failure policy: restart after 60s on 1st, 2nd, 3rd+ failure
sc.exe failure $ServiceName reset= 86400 actions= restart/60000/restart/60000/restart/60000

# Start the service
Start-Service -Name $ServiceName
Write-Host "Service '$ServiceName' started successfully."
