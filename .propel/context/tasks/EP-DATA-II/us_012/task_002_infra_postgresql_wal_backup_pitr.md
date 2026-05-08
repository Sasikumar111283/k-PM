---
title: "Task 002 – PostgreSQL WAL Archiving + Daily Backup + PITR Configuration + Operational Runbook"
task_id: "task_002"
story_id: "us_012"
epic: "EP-DATA-II"
layer: "Infrastructure"
status: "In Progress"
estimated_effort_hours: 4
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_012 — Column-Level PHI Encryption + DB Backup + PITR
- **Story Location:** .propel/context/tasks/EP-DATA-II/us_012/us_012.md
- **Acceptance Criteria:**
  - AC-4: PostgreSQL WAL-archiving configuration applied → daily full base backup created; WAL segments archived; point-in-time recovery possible to any second within the last 30 days (DR-013).
  - AC-5: Simulated data loss → PITR recovery to target time restores DB to within 5 minutes of target; all migrated schema structures intact.
- **Edge Cases:**
  - WAL archive disk fills up → PostgreSQL halts WAL archiving and logs `archive_command` failure; operations must be alerted before archive storage reaches 80% capacity. Monitoring threshold documented in this runbook.
  - Data Protection key ring lost → encrypted PHI unreadable. Key ring backup procedure documented in this task.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | No |
| **Figma URL** | N/A |
| **Wireframe Status** | N/A |
| **Wireframe Type** | N/A |
| **Wireframe Path/URL** | N/A |
| **Screen Spec** | N/A |
| **UXR Requirements** | N/A |
| **Design Tokens** | N/A |

> Infrastructure + operational configuration — no user-facing UI in this task.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Database | PostgreSQL | 16 |
| Backup | `pg_basebackup` | PostgreSQL 16 built-in |
| WAL Archiving | PostgreSQL `archive_command` (file-system copy or `pgBackRest`) | 16 |
| Scheduler | Windows Task Scheduler (for daily backup job on Windows host) | Windows 10/Server |
| Backend | ASP.NET Core | .NET 8 LTS |
| Mobile | N/A | — |
| AI/ML | N/A | — |

> **WAL archiving approach for Windows host:** The system is deployed on Windows (IIS, Windows Service per us_002/task_002). PostgreSQL 16 on Windows supports WAL archiving via `archive_command` in `postgresql.conf`. The `archive_command` copies WAL segment files to a local or network archive directory using `copy` (Windows native) or `robocopy`. A daily base backup is triggered via Windows Task Scheduler running `pg_basebackup`.

## AI References (AI Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **AI Impact** | No |
| **AIR Requirements** | N/A |
| **AI Pattern** | N/A |
| **Prompt Template Path** | N/A |
| **Guardrails Config** | N/A |
| **Model Provider** | N/A |

## Mobile References (Mobile Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **Mobile Impact** | No |
| **Platform Target** | N/A |
| **Min OS Version** | N/A |
| **Mobile Framework** | N/A |

## Task Overview
Configure PostgreSQL WAL archiving, a daily `pg_basebackup` job, 30-day WAL retention, and document the point-in-time recovery procedure. Also document the Data Protection key ring backup procedure (from us_012/task_001 edge case). All configuration changes are to PostgreSQL server files and Windows Task Scheduler — no EF Core migration needed for this task.

Key design decisions:
1. **`archive_mode = on` + `archive_command`** — These `postgresql.conf` settings enable WAL archiving. Each completed WAL segment is copied to the archive directory. The `archive_command` must return exit code 0 only on successful copy — PostgreSQL retries the command on failure (edge case: disk full causes repeated failure, halting WAL production after `max_wal_size` is reached).
2. **30-day WAL retention** — WAL archive directory contains all WAL segments from the last 30 days. Segments older than 30 days are pruned by the daily cleanup script (PowerShell). The base backup and its associated WAL segments together enable PITR to any point in the covered window.
3. **Daily base backup via `pg_basebackup`** — A Windows Task Scheduler job runs daily at 02:00 (off-peak) calling `pg_basebackup -D <backup_dir> -Ft -z -P`. The `-z` flag compresses the backup; `-Ft` produces tar format. Backup files are named with the date: `backup_YYYY-MM-DD/`.
4. **30-day backup retention cleanup** — A companion PowerShell script (`cleanup-old-backups.ps1`) deletes base backup directories and WAL segments older than 30 days. Scheduled to run after the backup job.
5. **PITR recovery procedure** — Documented step-by-step: restore base backup, configure `recovery.conf` (or `postgresql.auto.conf` on PG 12+) with `restore_command` and `recovery_target_time`, start PostgreSQL and let it replay WAL. PostgreSQL 16 uses `recovery_target_time` in `postgresql.conf` (not a separate `recovery.conf`).
6. **80% disk alert threshold** — The monitoring script checks archive directory disk usage and logs a WARNING to Windows Event Log when >80% full. Hangfire `PingJob` extension or a separate Windows Service task runs this check hourly.
7. **Key ring backup procedure** — `DataProtection:KeyRingPath` directory must be backed up alongside the PostgreSQL base backup. Without the key ring, all PHI columns are unreadable. Key ring backup runs daily after the DB backup.

## Dependent Tasks
- **us_012/task_001** — `DataProtection:KeyRingPath` established; key ring backup procedure references this path.
- **us_002/task_002** — Windows Server + IIS deployment established (Task Scheduler context).

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | `infra/db/postgresql.conf.patch` | Infrastructure — WAL archiving settings to merge into postgresql.conf |
| CREATE | `infra/db/scripts/backup-postgresql.ps1` | Infrastructure — Daily pg_basebackup PowerShell script |
| CREATE | `infra/db/scripts/cleanup-old-backups.ps1` | Infrastructure — Prune base backups + WAL segments older than 30 days |
| CREATE | `infra/db/scripts/check-archive-disk.ps1` | Infrastructure — 80% disk alert script |
| CREATE | `infra/db/scripts/restore-pitr.ps1` | Infrastructure — Guided PITR recovery PowerShell script |
| CREATE | `infra/db/BACKUP_RUNBOOK.md` | Infrastructure — Operational runbook: backup procedure, PITR steps, key ring backup |
| CREATE | `infra/db/scripts/backup-keyring.ps1` | Infrastructure — Data Protection key ring daily backup script |

## Implementation Plan

1. **Create `postgresql.conf.patch` with WAL archiving settings**
   ```ini
   # infra/db/postgresql.conf.patch
   # Merge these settings into the PostgreSQL data directory's postgresql.conf
   # Location on Windows: C:\Program Files\PostgreSQL\16\data\postgresql.conf

   wal_level = replica              # Required for WAL archiving (default is minimal on some installs)
   archive_mode = on                # Enable WAL archiving
   archive_command = 'copy "%p" "C:\\PropelIQ\\WALArchive\\%f"'
   # %p = full path to WAL segment file; %f = WAL segment filename
   # archive_command must return 0 only on successful copy
   # On Windows, 'copy' returns 0 on success

   max_wal_size = 1GB               # Maximum WAL size before forced checkpoint
   wal_keep_size = 512MB            # Retain WAL locally for streaming replication (future)

   # PITR recovery settings (applied during recovery only — comment out in normal operation)
   # recovery_target_time = '2026-05-06 03:00:00 UTC'
   # restore_command = 'copy "C:\\PropelIQ\\WALArchive\\%f" "%p"'
   ```
   > After editing `postgresql.conf`, restart PostgreSQL service: `Restart-Service -Name postgresql-x64-16`

2. **Create `backup-postgresql.ps1`**
   ```powershell
   # infra/db/scripts/backup-postgresql.ps1
   # Runs daily at 02:00 via Windows Task Scheduler
   # Requires: pg_basebackup in PATH (PostgreSQL bin directory)

   param(
       [string]$BackupRootPath = "C:\PropelIQ\Backups\DB",
       [string]$PgHost = "localhost",
       [string]$PgPort = "5432",
       [string]$PgUser = "postgres"
   )

   $DateStamp = Get-Date -Format "yyyy-MM-dd"
   $BackupDir = Join-Path $BackupRootPath "backup_$DateStamp"

   Write-Host "Starting PostgreSQL base backup to $BackupDir"

   & pg_basebackup `
       --host=$PgHost `
       --port=$PgPort `
       --username=$PgUser `
       --pgdata=$BackupDir `
       --format=tar `
       --gzip `
       --progress `
       --checkpoint=fast

   if ($LASTEXITCODE -ne 0) {
       Write-Error "pg_basebackup failed with exit code $LASTEXITCODE"
       exit 1
   }

   Write-Host "Backup completed: $BackupDir"
   Write-EventLog -LogName Application -Source "PropelIQ-Backup" `
       -EventId 1001 -EntryType Information `
       -Message "PostgreSQL base backup completed: $BackupDir"
   ```

3. **Create `cleanup-old-backups.ps1`**
   ```powershell
   # infra/db/scripts/cleanup-old-backups.ps1
   param(
       [string]$BackupRootPath = "C:\PropelIQ\Backups\DB",
       [string]$WalArchivePath = "C:\PropelIQ\WALArchive",
       [int]$RetentionDays = 30
   )

   $CutoffDate = (Get-Date).AddDays(-$RetentionDays)

   # Remove base backups older than 30 days
   Get-ChildItem -Path $BackupRootPath -Directory |
       Where-Object { $_.LastWriteTime -lt $CutoffDate } |
       ForEach-Object {
           Write-Host "Removing old backup: $($_.FullName)"
           Remove-Item -Path $_.FullName -Recurse -Force
       }

   # Remove WAL segments older than 30 days
   Get-ChildItem -Path $WalArchivePath -File |
       Where-Object { $_.LastWriteTime -lt $CutoffDate } |
       ForEach-Object {
           Remove-Item -Path $_.FullName -Force
       }

   Write-Host "Cleanup complete. Retained last $RetentionDays days of backups and WAL."
   ```

4. **Create `check-archive-disk.ps1` (80% alert)**
   ```powershell
   # infra/db/scripts/check-archive-disk.ps1
   param(
       [string]$WalArchivePath = "C:\PropelIQ\WALArchive",
       [int]$AlertThresholdPercent = 80
   )

   $Drive = Split-Path -Qualifier $WalArchivePath
   $Disk = Get-PSDrive -Name ($Drive.TrimEnd(':'))
   $UsedPercent = [math]::Round(($Disk.Used / ($Disk.Used + $Disk.Free)) * 100, 1)

   if ($UsedPercent -ge $AlertThresholdPercent) {
       $Message = "WAL archive disk usage is at $UsedPercent% (threshold: $AlertThresholdPercent%). Immediate action required."
       Write-Warning $Message
       Write-EventLog -LogName Application -Source "PropelIQ-Backup" `
           -EventId 2001 -EntryType Warning -Message $Message
   } else {
       Write-Host "WAL archive disk usage: $UsedPercent% — OK"
   }
   ```

5. **Create `backup-keyring.ps1`**
   ```powershell
   # infra/db/scripts/backup-keyring.ps1
   # Back up Data Protection key ring alongside DB backup
   param(
       [string]$KeyRingPath = "C:\PropelIQ\KeyRing",
       [string]$KeyRingBackupRoot = "C:\PropelIQ\Backups\KeyRing"
   )

   $DateStamp = Get-Date -Format "yyyy-MM-dd"
   $DestPath = Join-Path $KeyRingBackupRoot "keyring_$DateStamp"

   Copy-Item -Path $KeyRingPath -Destination $DestPath -Recurse -Force
   Write-Host "Key ring backed up to: $DestPath"
   Write-EventLog -LogName Application -Source "PropelIQ-Backup" `
       -EventId 1002 -EntryType Information `
       -Message "Data Protection key ring backed up to: $DestPath"
   ```

6. **Create `restore-pitr.ps1` (PITR guidance script)**
   ```powershell
   # infra/db/scripts/restore-pitr.ps1
   # Guided PITR recovery — run in TEST ENVIRONMENT ONLY for AC-5 validation
   param(
       [Parameter(Mandatory)][string]$TargetTime,     # e.g., "2026-05-06 03:00:00 UTC"
       [string]$BackupDir,                             # e.g., "C:\PropelIQ\Backups\DB\backup_2026-05-05"
       [string]$PgDataDir = "C:\Program Files\PostgreSQL\16\data",
       [string]$WalArchivePath = "C:\PropelIQ\WALArchive"
   )

   Write-Host "PITR Recovery Steps:"
   Write-Host "1. Stop PostgreSQL service"
   Write-Host "   Stop-Service postgresql-x64-16"
   Write-Host "2. Clear data directory (DESTRUCTIVE)"
   Write-Host "   Remove-Item '$PgDataDir\*' -Recurse -Force"
   Write-Host "3. Restore base backup:"
   Write-Host "   tar -xzf '$BackupDir\base.tar.gz' -C '$PgDataDir'"
   Write-Host "4. Add to postgresql.conf:"
   Write-Host "   restore_command = 'copy `"$WalArchivePath\%f`" `"%p`"'"
   Write-Host "   recovery_target_time = '$TargetTime'"
   Write-Host "   recovery_target_action = 'promote'"
   Write-Host "5. Create recovery signal file:"
   Write-Host "   New-Item '$PgDataDir\recovery.signal' -ItemType File"
   Write-Host "6. Start PostgreSQL:"
   Write-Host "   Start-Service postgresql-x64-16"
   Write-Host "7. Monitor logs until 'database system is ready to accept connections'"
   ```

7. **Register Windows Task Scheduler jobs**
   ```powershell
   # Register daily backup task (run as SYSTEM or dedicated service account)
   $Action = New-ScheduledTaskAction -Execute "powershell.exe" `
       -Argument "-NonInteractive -File C:\PropelIQ\Scripts\backup-postgresql.ps1"
   $Trigger = New-ScheduledTaskTrigger -Daily -At "02:00AM"
   Register-ScheduledTask -TaskName "PropelIQ-DB-Backup" -Action $Action -Trigger $Trigger `
       -RunLevel Highest -User "SYSTEM"

   # Register daily cleanup task (30 min after backup)
   $CleanupAction = New-ScheduledTaskAction -Execute "powershell.exe" `
       -Argument "-NonInteractive -File C:\PropelIQ\Scripts\cleanup-old-backups.ps1"
   $CleanupTrigger = New-ScheduledTaskTrigger -Daily -At "02:30AM"
   Register-ScheduledTask -TaskName "PropelIQ-DB-Cleanup" -Action $CleanupAction `
       -Trigger $CleanupTrigger -RunLevel Highest -User "SYSTEM"

   # Register hourly disk check
   $DiskAction = New-ScheduledTaskAction -Execute "powershell.exe" `
       -Argument "-NonInteractive -File C:\PropelIQ\Scripts\check-archive-disk.ps1"
   $DiskTrigger = New-ScheduledTaskTrigger -RepetitionInterval (New-TimeSpan -Hours 1) `
       -Once -At (Get-Date)
   Register-ScheduledTask -TaskName "PropelIQ-WAL-DiskCheck" -Action $DiskAction `
       -Trigger $DiskTrigger -RunLevel Highest -User "SYSTEM"
   ```

8. **Create `BACKUP_RUNBOOK.md`**
   Document:
   - WAL archiving setup steps (postgresql.conf.patch application, service restart)
   - Daily backup job registration commands
   - 30-day retention policy
   - PITR procedure (reference `restore-pitr.ps1`)
   - Key ring backup procedure (reference `backup-keyring.ps1`)
   - Key ring rotation procedure (rotate `IDataProtector` purpose string to `v2`, re-encrypt PHI columns)
   - 80% disk threshold alert response procedure
   - HIPAA 6-year audit log retention note (separate from 30-day DB backup — AuditLog archival is a separate operational concern)

## Current Project State
```
PropelIQ_CK_AB/
├── infra/                                       ← CREATE
│   └── db/
│       ├── postgresql.conf.patch
│       ├── BACKUP_RUNBOOK.md
│       └── scripts/
│           ├── backup-postgresql.ps1
│           ├── cleanup-old-backups.ps1
│           ├── check-archive-disk.ps1
│           ├── restore-pitr.ps1
│           └── backup-keyring.ps1
```

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | `infra/db/postgresql.conf.patch` | WAL archiving settings: `archive_mode=on`, `archive_command`, `wal_level=replica` |
| CREATE | `infra/db/scripts/backup-postgresql.ps1` | Daily `pg_basebackup` with tar+gzip; Windows Event Log on success |
| CREATE | `infra/db/scripts/cleanup-old-backups.ps1` | Prune base backups + WAL segments older than 30 days |
| CREATE | `infra/db/scripts/check-archive-disk.ps1` | Hourly 80% disk usage alert via Windows Event Log |
| CREATE | `infra/db/scripts/restore-pitr.ps1` | Guided PITR recovery steps (test environment only) |
| CREATE | `infra/db/scripts/backup-keyring.ps1` | Daily Data Protection key ring backup |
| CREATE | `infra/db/BACKUP_RUNBOOK.md` | Operational runbook: backup, PITR, key ring rotation, disk alert response |

## External References
- [PostgreSQL 16 — WAL archiving](https://www.postgresql.org/docs/16/continuous-archiving.html)
- [PostgreSQL 16 — pg_basebackup](https://www.postgresql.org/docs/16/app-pgbasebackup.html)
- [PostgreSQL 16 — Point-In-Time Recovery (PITR)](https://www.postgresql.org/docs/16/continuous-archiving.html#BACKUP-PITR-RECOVERY)
- [DR-013 — Daily backup + PITR requirement](../../../docs/design.md)
- [NFR-010 — HIPAA 6-year audit retention](../../../docs/design.md)
- [HIPAA 45 CFR §164.312(a)(2)(ii) — Emergency access controls](https://www.hhs.gov/hipaa/for-professionals/security/laws-regulations/index.html)

## Build Commands
```powershell
# Apply postgresql.conf changes (run on the PostgreSQL server host)
# Merge settings from postgresql.conf.patch into C:\Program Files\PostgreSQL\16\data\postgresql.conf
Restart-Service postgresql-x64-16

# Register Task Scheduler jobs (run as Administrator)
# (see Implementation Plan step 7)

# Validate WAL archiving is active
# psql: SELECT pg_walfile_name(pg_current_wal_lsn()), pg_is_in_recovery();
```

## Implementation Validation Strategy
- [ ] `postgresql.conf` updated with `archive_mode=on`, `wal_level=replica`, `archive_command` pointing to WAL archive directory
- [ ] PostgreSQL service restarted successfully
- [ ] WAL segments appearing in `C:\PropelIQ\WALArchive\` after activity (AC-4)
- [ ] `backup-postgresql.ps1` runs successfully and creates `backup_YYYY-MM-DD/` directory with `base.tar.gz`
- [ ] Windows Task Scheduler tasks registered: `PropelIQ-DB-Backup` (daily 02:00), `PropelIQ-DB-Cleanup` (daily 02:30), `PropelIQ-WAL-DiskCheck` (hourly)
- [ ] `cleanup-old-backups.ps1` removes entries older than 30 days in test
- [ ] `check-archive-disk.ps1` emits Warning event to Application event log when >80% threshold (test with synthetic threshold)
- [ ] PITR recovery validated in test environment: restore base backup + WAL replay to target time → schema intact, data restored within 5 minutes of target time (AC-5)
- [ ] `BACKUP_RUNBOOK.md` reviewed by operations team

## Implementation Checklist
- [x] Create `infra/db/postgresql.conf.patch` with `archive_mode`, `archive_command`, `wal_level=replica`, `max_wal_size`
- [ ] Apply patch to `postgresql.conf` on dev/test server; restart PostgreSQL; verify WAL files appear in archive directory — **BLOCKED: requires production/test PostgreSQL server access**
- [x] Create `backup-postgresql.ps1`: `pg_basebackup -Ft -z -P`; Windows Event Log on success/failure
- [x] Create `cleanup-old-backups.ps1`: remove base backup dirs + WAL segments older than 30 days
- [x] Create `check-archive-disk.ps1`: disk usage check; Windows Event Log warning at ≥80%
- [x] Create `restore-pitr.ps1`: guided step-by-step PITR script (test environment only)
- [x] Create `backup-keyring.ps1`: copy `DataProtection:KeyRingPath` directory to dated backup folder
- [ ] Register all 4 Windows Task Scheduler tasks (DB backup, key ring backup, cleanup, disk check) — **BLOCKED: requires production/test server access**
- [ ] Validate AC-4: WAL archive populated + base backup created — **BLOCKED: requires PostgreSQL server**
- [ ] Validate AC-5: perform PITR in test environment; confirm schema integrity and recovery within 5 minutes — **BLOCKED: requires PostgreSQL server**
- [x] Create `BACKUP_RUNBOOK.md` covering all procedures
