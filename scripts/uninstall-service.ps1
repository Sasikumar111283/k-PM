#Requires -RunAsAdministrator
param([string]$ServiceName = "PropelIQ API")

if (Get-Service -Name $ServiceName -ErrorAction SilentlyContinue) {
    Stop-Service -Name $ServiceName -Force
    sc.exe delete $ServiceName
    Write-Host "Service '$ServiceName' stopped and deleted."
} else {
    Write-Warning "Service '$ServiceName' not found — nothing to uninstall."
}
