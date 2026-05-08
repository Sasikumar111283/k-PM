#Requires -Version 5.1
<#
.SYNOPSIS
    Daily PostgreSQL base backup for PropelIQ using pg_basebackup.

.DESCRIPTION
    Creates a dated tar+gzip base backup under $BackupRootPath\backup_YYYY-MM-DD\.
    On success, writes an Information event to the Windows Application event log.
    On failure, writes an Error event and exits with code 1 so Windows Task Scheduler
    marks the run as failed.

    Run as: SYSTEM (or a dedicated service account with BACKUP privileges in PostgreSQL).
    Schedule: Daily at 02:00 via Windows Task Scheduler (see BACKUP_RUNBOOK.md).

.PARAMETER BackupRootPath
    Root directory that holds dated backup subdirectories.
    Default: C:\PropelIQ\Backups\DB

.PARAMETER PgHost
    PostgreSQL host. Default: localhost

.PARAMETER PgPort
    PostgreSQL port. Default: 5432

.PARAMETER PgUser
    PostgreSQL superuser or replication role. Default: postgres
    Password must be stored in %APPDATA%\postgresql\pgpass.conf (or PGPASSFILE env var)
    to avoid an interactive prompt.

.EXAMPLE
    powershell.exe -NonInteractive -File "C:\PropelIQ\Scripts\backup-postgresql.ps1"
#>

[CmdletBinding()]
param(
    [string]$BackupRootPath = 'C:\PropelIQ\Backups\DB',
    [string]$PgHost         = 'localhost',
    [string]$PgPort         = '5432',
    [string]$PgUser         = 'postgres'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# ---------------------------------------------------------------------------
# Ensure Windows Event Log source exists (must be run once as Administrator)
# ---------------------------------------------------------------------------
$EventSource = 'PropelIQ-Backup'
if (-not [System.Diagnostics.EventLog]::SourceExists($EventSource)) {
    New-EventLog -LogName Application -Source $EventSource
}

# ---------------------------------------------------------------------------
# Build destination path
# ---------------------------------------------------------------------------
$DateStamp = Get-Date -Format 'yyyy-MM-dd'
$BackupDir = Join-Path $BackupRootPath "backup_$DateStamp"

if (Test-Path $BackupDir) {
    Write-Warning "Backup directory already exists — removing stale run: $BackupDir"
    Remove-Item -Path $BackupDir -Recurse -Force
}

New-Item -ItemType Directory -Force -Path $BackupDir | Out-Null

Write-Host "$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss') Starting PostgreSQL base backup to $BackupDir"

# ---------------------------------------------------------------------------
# Run pg_basebackup
# ---------------------------------------------------------------------------
# -Ft   = tar format (produces base.tar.gz + pg_wal.tar.gz)
# -z    = gzip compression
# -P    = progress reporting to stdout
# --checkpoint=fast  = avoid waiting for next scheduled checkpoint
& pg_basebackup `
    --host=$PgHost `
    --port=$PgPort `
    --username=$PgUser `
    --pgdata=$BackupDir `
    --format=tar `
    --gzip `
    --progress `
    --checkpoint=fast

$ExitCode = $LASTEXITCODE

if ($ExitCode -ne 0) {
    $ErrorMsg = "pg_basebackup FAILED for $DateStamp — exit code $ExitCode. Check PostgreSQL logs."
    Write-Error $ErrorMsg
    Write-EventLog -LogName Application -Source $EventSource `
        -EventId 2002 -EntryType Error -Message $ErrorMsg
    exit 1
}

$SuccessMsg = "PostgreSQL base backup completed successfully: $BackupDir"
Write-Host "$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss') $SuccessMsg"
Write-EventLog -LogName Application -Source $EventSource `
    -EventId 1001 -EntryType Information -Message $SuccessMsg
