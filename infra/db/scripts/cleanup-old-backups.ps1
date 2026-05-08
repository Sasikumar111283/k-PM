#Requires -Version 5.1
<#
.SYNOPSIS
    Prunes PostgreSQL base backups and WAL archive segments older than 30 days.

.DESCRIPTION
    Removes dated backup directories (backup_YYYY-MM-DD\) and individual WAL segment
    files whose LastWriteTime is older than $RetentionDays from both:
      - $BackupRootPath  (base backups)
      - $WalArchivePath  (WAL segments)

    IMPORTANT: Do NOT run this script if no successful base backup exists within the
    retention window — retaining at least one base backup is required for PITR.
    The script checks that at least one backup directory remains after pruning and
    aborts the WAL cleanup if no base backup survives.

    Schedule: Daily at 02:30 (30 minutes after backup-postgresql.ps1).

.PARAMETER BackupRootPath
    Directory holding dated base backup subdirectories. Default: C:\PropelIQ\Backups\DB

.PARAMETER WalArchivePath
    WAL archive directory receiving segments from archive_command. Default: C:\PropelIQ\WALArchive

.PARAMETER RetentionDays
    Number of days to retain backups and WAL segments. Default: 30
#>

[CmdletBinding(SupportsShouldProcess)]
param(
    [string]$BackupRootPath = 'C:\PropelIQ\Backups\DB',
    [string]$WalArchivePath = 'C:\PropelIQ\WALArchive',
    [int]   $RetentionDays  = 30
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$CutoffDate = (Get-Date).AddDays(-$RetentionDays)
Write-Host "$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss') Cleanup — cutoff date: $($CutoffDate.ToString('yyyy-MM-dd HH:mm:ss')) (retaining last $RetentionDays days)"

# ---------------------------------------------------------------------------
# 1. Remove base backup directories older than retention window
# ---------------------------------------------------------------------------
$OldBackups = Get-ChildItem -Path $BackupRootPath -Directory |
    Where-Object { $_.LastWriteTime -lt $CutoffDate }

foreach ($Dir in $OldBackups) {
    if ($PSCmdlet.ShouldProcess($Dir.FullName, 'Remove old base backup')) {
        Write-Host "Removing old base backup: $($Dir.FullName)"
        Remove-Item -Path $Dir.FullName -Recurse -Force
    }
}

# Guard: ensure at least one base backup survives after pruning
$RemainingBackups = @(Get-ChildItem -Path $BackupRootPath -Directory)
if ($RemainingBackups.Count -eq 0) {
    Write-Warning "No base backups remain after cleanup — skipping WAL archive pruning to preserve recoverability."
    exit 0
}

# ---------------------------------------------------------------------------
# 2. Remove WAL segment files older than retention window
# ---------------------------------------------------------------------------
$OldWalFiles = Get-ChildItem -Path $WalArchivePath -File |
    Where-Object { $_.LastWriteTime -lt $CutoffDate }

$WalRemoved = 0
foreach ($File in $OldWalFiles) {
    if ($PSCmdlet.ShouldProcess($File.FullName, 'Remove old WAL segment')) {
        Remove-Item -Path $File.FullName -Force
        $WalRemoved++
    }
}

Write-Host "$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss') Cleanup complete — removed $($OldBackups.Count) base backup(s), $WalRemoved WAL segment(s). Remaining base backups: $($RemainingBackups.Count)."
