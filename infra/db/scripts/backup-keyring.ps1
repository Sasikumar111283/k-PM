#Requires -Version 5.1
<#
.SYNOPSIS
    Daily backup of the ASP.NET Core Data Protection key ring for PropelIQ.

.DESCRIPTION
    The Data Protection key ring (DataProtection:KeyRingPath in appsettings.json) holds
    the encryption keys used to protect PHI columns via PhiEncryptedConverter (us_012/task_001).
    If the key ring is lost, all encrypted PHI columns become permanently unreadable.

    This script copies the key ring directory to a dated folder under $KeyRingBackupRoot.
    Backups older than $RetentionDays are pruned to match the PostgreSQL backup window.

    Schedule: Daily at 02:15 (after backup-postgresql.ps1 at 02:00, before cleanup at 02:30).

    SECURITY NOTE: The key ring backup directory must be protected with the same access
    controls as the key ring itself. Only the application service account and designated
    administrators should have read access:
      icacls "C:\PropelIQ\Backups\KeyRing" /inheritance:r
      icacls "C:\PropelIQ\Backups\KeyRing" /grant "PROPELIQ\propeliq-svc:(OI)(CI)F"
      icacls "C:\PropelIQ\Backups\KeyRing" /grant "BUILTIN\Administrators:(OI)(CI)F"

.PARAMETER KeyRingPath
    Source key ring directory set in DataProtection:KeyRingPath. Default: C:\PropelIQ\KeyRing

.PARAMETER KeyRingBackupRoot
    Root directory for dated key ring backup copies. Default: C:\PropelIQ\Backups\KeyRing

.PARAMETER RetentionDays
    Number of days of key ring backups to retain. Default: 30
#>

[CmdletBinding(SupportsShouldProcess)]
param(
    [string]$KeyRingPath       = 'C:\PropelIQ\KeyRing',
    [string]$KeyRingBackupRoot = 'C:\PropelIQ\Backups\KeyRing',
    [int]   $RetentionDays     = 30
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$EventSource = 'PropelIQ-Backup'
if (-not [System.Diagnostics.EventLog]::SourceExists($EventSource)) {
    New-EventLog -LogName Application -Source $EventSource
}

# ---------------------------------------------------------------------------
# Validate key ring source exists
# ---------------------------------------------------------------------------
if (-not (Test-Path $KeyRingPath)) {
    $Msg = "Key ring directory not found: $KeyRingPath — backup aborted."
    Write-Error $Msg
    Write-EventLog -LogName Application -Source $EventSource `
        -EventId 2003 -EntryType Error -Message $Msg
    exit 1
}

# ---------------------------------------------------------------------------
# Copy key ring to dated backup directory
# ---------------------------------------------------------------------------
$DateStamp = Get-Date -Format 'yyyy-MM-dd'
$DestPath  = Join-Path $KeyRingBackupRoot "keyring_$DateStamp"

New-Item -ItemType Directory -Force -Path $KeyRingBackupRoot | Out-Null

if ($PSCmdlet.ShouldProcess($DestPath, 'Copy key ring')) {
    Copy-Item -Path $KeyRingPath -Destination $DestPath -Recurse -Force
    Write-Host "$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss') Key ring backed up to: $DestPath"

    Write-EventLog -LogName Application -Source $EventSource `
        -EventId 1002 -EntryType Information `
        -Message "Data Protection key ring backed up to: $DestPath"
}

# ---------------------------------------------------------------------------
# Prune old key ring backups beyond retention window
# ---------------------------------------------------------------------------
$CutoffDate   = (Get-Date).AddDays(-$RetentionDays)
$OldKeyRings  = Get-ChildItem -Path $KeyRingBackupRoot -Directory |
    Where-Object { $_.LastWriteTime -lt $CutoffDate }

foreach ($Dir in $OldKeyRings) {
    if ($PSCmdlet.ShouldProcess($Dir.FullName, 'Remove old key ring backup')) {
        Remove-Item -Path $Dir.FullName -Recurse -Force
        Write-Host "Removed old key ring backup: $($Dir.FullName)"
    }
}

Write-Host "$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss') Key ring backup complete. Pruned $($OldKeyRings.Count) old backup(s)."
