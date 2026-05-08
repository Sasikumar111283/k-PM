#Requires -Version 5.1
<#
.SYNOPSIS
    Checks WAL archive disk usage and emits a Warning event when usage exceeds threshold.

.DESCRIPTION
    Reads disk utilisation for the drive hosting $WalArchivePath.
    If used percentage >= $AlertThresholdPercent, writes an Error-level entry to the
    Windows Application event log (EventId 2001) so SIEM / monitoring tools can alert.
    Below the threshold, writes an Information entry (EventId 1003) for audit trail.

    Operations response when >80%:
      1. Move or archive WAL segments to a second drive immediately.
      2. Investigate why cleanup-old-backups.ps1 did not prune old segments.
      3. Increase disk capacity or reduce RetentionDays temporarily.

    Schedule: Hourly via Windows Task Scheduler (PropelIQ-WAL-DiskCheck).

.PARAMETER WalArchivePath
    Path to the WAL archive directory. Used to determine the monitored drive.
    Default: C:\PropelIQ\WALArchive

.PARAMETER AlertThresholdPercent
    Integer percentage (0-100) at which to raise a Warning. Default: 80
#>

[CmdletBinding()]
param(
    [string]$WalArchivePath          = 'C:\PropelIQ\WALArchive',
    [ValidateRange(1,100)]
    [int]   $AlertThresholdPercent   = 80
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$EventSource = 'PropelIQ-Backup'
if (-not [System.Diagnostics.EventLog]::SourceExists($EventSource)) {
    New-EventLog -LogName Application -Source $EventSource
}

# Resolve the drive letter from the archive path
$DriveLetter = (Split-Path -Qualifier $WalArchivePath).TrimEnd(':')

$Drive = Get-PSDrive -Name $DriveLetter -ErrorAction Stop
$TotalBytes = $Drive.Used + $Drive.Free

if ($TotalBytes -le 0) {
    Write-Warning "Unable to determine disk size for drive $DriveLetter — skipping check."
    exit 0
}

$UsedPercent = [math]::Round(($Drive.Used / $TotalBytes) * 100, 1)
$Timestamp   = Get-Date -Format 'yyyy-MM-dd HH:mm:ss'

if ($UsedPercent -ge $AlertThresholdPercent) {
    $Message = "[$Timestamp] WAL archive disk on $DriveLetter`: is at $UsedPercent% (threshold: $AlertThresholdPercent%). Immediate action required — see BACKUP_RUNBOOK.md §Disk-Alert-Response."
    Write-Warning $Message
    Write-EventLog -LogName Application -Source $EventSource `
        -EventId 2001 -EntryType Warning -Message $Message
} else {
    $Message = "[$Timestamp] WAL archive disk on $DriveLetter`: usage is $UsedPercent% — within acceptable range (threshold: $AlertThresholdPercent%)."
    Write-Host $Message
    Write-EventLog -LogName Application -Source $EventSource `
        -EventId 1003 -EntryType Information -Message $Message
}
