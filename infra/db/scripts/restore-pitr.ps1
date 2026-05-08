#Requires -Version 5.1
<#
.SYNOPSIS
    Guided Point-In-Time Recovery (PITR) script for PropelIQ PostgreSQL database.

.DESCRIPTION
    *** RUN IN TEST / DR ENVIRONMENT ONLY — DESTRUCTIVE OPERATION ***

    This script prints each PITR step and, when -Execute is specified, performs them.
    The default mode (-Execute:$false) is a dry-run that prints commands without
    executing destructive operations — safe for review and rehearsal.

    PostgreSQL 16 PITR process (no separate recovery.conf — settings go in postgresql.conf):
      1. Stop PostgreSQL service.
      2. Clear the PostgreSQL data directory.
      3. Restore the chosen base backup (base.tar.gz → data directory).
      4. Append restore_command, recovery_target_time, and recovery_target_action to
         postgresql.conf.
      5. Create recovery.signal file in the data directory.
      6. Start PostgreSQL — it replays WAL until the target time, then promotes.
      7. Verify schema integrity with a spot-check query.

    Acceptance criteria (AC-5): Recovery to target time within 5 minutes of wall-clock
    target; all migrated schema structures intact.

.PARAMETER TargetTime
    The recovery target timestamp in UTC. Example: "2026-05-06 03:00:00 UTC"
    PostgreSQL will replay WAL up to (but not including) this timestamp.

.PARAMETER BackupDir
    Path to the base backup directory to restore from.
    Example: C:\PropelIQ\Backups\DB\backup_2026-05-06

.PARAMETER PgDataDir
    PostgreSQL data directory. Default: C:\Program Files\PostgreSQL\16\data

.PARAMETER WalArchivePath
    WAL archive directory — used for restore_command. Default: C:\PropelIQ\WALArchive

.PARAMETER PgServiceName
    Windows service name for PostgreSQL. Default: postgresql-x64-16

.PARAMETER Execute
    When specified, performs destructive steps (stop service, clear data dir, etc.).
    Default: $false (dry-run / print-only mode).

.EXAMPLE
    # Dry run — review steps without making any changes
    .\restore-pitr.ps1 -TargetTime "2026-05-06 03:00:00 UTC" `
                       -BackupDir "C:\PropelIQ\Backups\DB\backup_2026-05-05"

.EXAMPLE
    # Execute PITR (TEST ENVIRONMENT ONLY)
    .\restore-pitr.ps1 -TargetTime "2026-05-06 03:00:00 UTC" `
                       -BackupDir "C:\PropelIQ\Backups\DB\backup_2026-05-05" `
                       -Execute
#>

[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory)]
    [string]$TargetTime,

    [Parameter(Mandatory)]
    [string]$BackupDir,

    [string]$PgDataDir      = 'C:\Program Files\PostgreSQL\16\data',
    [string]$WalArchivePath = 'C:\PropelIQ\WALArchive',
    [string]$PgServiceName  = 'postgresql-x64-16',
    [switch]$Execute
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Write-Step {
    param([int]$Number, [string]$Description, [string]$Command)
    Write-Host ""
    Write-Host "--- Step $Number : $Description ---" -ForegroundColor Cyan
    Write-Host "    $Command" -ForegroundColor Yellow
}

function Invoke-Step {
    param([string]$Command, [scriptblock]$Action)
    if ($Execute) {
        Write-Host "  [EXECUTING] $Command" -ForegroundColor Green
        & $Action
    } else {
        Write-Host "  [DRY-RUN]   $Command" -ForegroundColor DarkGray
    }
}

Write-Host "=========================================================" -ForegroundColor Magenta
Write-Host " PropelIQ PITR Recovery" -ForegroundColor Magenta
if ($Execute) {
    Write-Host " MODE: LIVE EXECUTION — DESTRUCTIVE" -ForegroundColor Red
} else {
    Write-Host " MODE: DRY-RUN (pass -Execute to perform actual recovery)" -ForegroundColor Green
}
Write-Host " Target time  : $TargetTime" -ForegroundColor Magenta
Write-Host " Base backup  : $BackupDir" -ForegroundColor Magenta
Write-Host " PG data dir  : $PgDataDir" -ForegroundColor Magenta
Write-Host " WAL archive  : $WalArchivePath" -ForegroundColor Magenta
Write-Host "=========================================================`n" -ForegroundColor Magenta

# ---- Step 1: Stop PostgreSQL ----
Write-Step 1 "Stop PostgreSQL service" "Stop-Service -Name '$PgServiceName' -Force"
Invoke-Step "Stop-Service '$PgServiceName'" {
    Stop-Service -Name $PgServiceName -Force
    Write-Host "  Service stopped."
}

# ---- Step 2: Clear data directory ----
Write-Step 2 "Clear PostgreSQL data directory (DESTRUCTIVE)" "Remove-Item '$PgDataDir\*' -Recurse -Force"
Invoke-Step "Remove-Item '$PgDataDir\*'" {
    if ($PSCmdlet.ShouldProcess($PgDataDir, 'Remove all contents')) {
        Remove-Item -Path "$PgDataDir\*" -Recurse -Force
        Write-Host "  Data directory cleared."
    }
}

# ---- Step 3: Restore base backup ----
$BaseTar = Join-Path $BackupDir 'base.tar.gz'
Write-Step 3 "Restore base backup" "tar -xzf '$BaseTar' -C '$PgDataDir'"
Invoke-Step "tar restore" {
    & tar -xzf $BaseTar -C $PgDataDir
    if ($LASTEXITCODE -ne 0) { throw "tar extraction failed with exit code $LASTEXITCODE" }
    Write-Host "  Base backup restored."
}

# ---- Step 4: Append PITR settings to postgresql.conf ----
$RecoverySettings = @"

# --- PITR Recovery Settings (added by restore-pitr.ps1 on $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')) ---
restore_command = 'copy "$WalArchivePath\%f" "%p"'
recovery_target_time = '$TargetTime'
recovery_target_action = 'promote'
"@

Write-Step 4 "Append restore_command + recovery_target_time to postgresql.conf" `
    "Add-Content '$PgDataDir\postgresql.conf'"
Invoke-Step "Add-Content postgresql.conf" {
    Add-Content -Path "$PgDataDir\postgresql.conf" -Value $RecoverySettings
    Write-Host "  PITR settings appended to postgresql.conf."
}

# ---- Step 5: Create recovery.signal ----
Write-Step 5 "Create recovery.signal file" "New-Item '$PgDataDir\recovery.signal' -ItemType File"
Invoke-Step "New-Item recovery.signal" {
    New-Item -Path "$PgDataDir\recovery.signal" -ItemType File -Force | Out-Null
    Write-Host "  recovery.signal created."
}

# ---- Step 6: Start PostgreSQL ----
Write-Step 6 "Start PostgreSQL service — WAL replay begins" "Start-Service -Name '$PgServiceName'"
Invoke-Step "Start-Service '$PgServiceName'" {
    Start-Service -Name $PgServiceName
    Write-Host "  Service started. Monitor PostgreSQL logs for 'database system is ready to accept connections'."
}

# ---- Step 7: Post-recovery verification ----
Write-Host ""
Write-Host "--- Step 7 : Post-Recovery Verification ---" -ForegroundColor Cyan
Write-Host "  Run these queries via psql or pgAdmin to verify schema integrity:" -ForegroundColor Yellow
Write-Host ""
Write-Host "  -- Confirm instance is no longer in recovery:" -ForegroundColor DarkGray
Write-Host "  SELECT pg_is_in_recovery();" -ForegroundColor White
Write-Host ""
Write-Host "  -- Confirm expected tables exist:" -ForegroundColor DarkGray
Write-Host "  SELECT table_name FROM information_schema.tables WHERE table_schema = 'public' ORDER BY table_name;" -ForegroundColor White
Write-Host ""
Write-Host "  -- Confirm WAL replay reached target time (check PG log for):" -ForegroundColor DarkGray
Write-Host "  'recovery stopping before commit of transaction ... at $TargetTime'" -ForegroundColor White
Write-Host ""
Write-Host "  -- After confirming recovery, remove PITR settings from postgresql.conf:" -ForegroundColor DarkGray
Write-Host "  Remove the restore_command, recovery_target_time, recovery_target_action lines," -ForegroundColor DarkGray
Write-Host "  then restart PostgreSQL: Restart-Service $PgServiceName" -ForegroundColor DarkGray
Write-Host ""

if (-not $Execute) {
    Write-Host "`n[DRY-RUN COMPLETE] Re-run with -Execute to perform actual recovery." -ForegroundColor Green
} else {
    Write-Host "`n[RECOVERY INITIATED] Monitor PostgreSQL service logs for completion." -ForegroundColor Magenta
}
