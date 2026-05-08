# PropelIQ — PostgreSQL Backup & PITR Operational Runbook

**Version:** 1.0  
**Last Updated:** 2026-05-08  
**Owner:** Platform / Infrastructure Team  
**Applies To:** PropelIQ production and DR environments — PostgreSQL 16 on Windows Server

---

## Table of Contents

1. [Overview](#1-overview)
2. [Directory Structure](#2-directory-structure)
3. [WAL Archiving Setup](#3-wal-archiving-setup)
4. [Daily Base Backup Job](#4-daily-base-backup-job)
5. [Daily Key Ring Backup Job](#5-daily-key-ring-backup-job)
6. [30-Day Retention Cleanup Job](#6-30-day-retention-cleanup-job)
7. [Hourly Disk Usage Alert Job](#7-hourly-disk-usage-alert-job)
8. [Windows Task Scheduler Registration](#8-windows-task-scheduler-registration)
9. [Point-In-Time Recovery (PITR) Procedure](#9-point-in-time-recovery-pitr-procedure)
10. [Key Ring Rotation Procedure](#10-key-ring-rotation-procedure)
11. [Disk Alert Response Procedure](#11-disk-alert-response-procedure)
12. [HIPAA Audit Log Retention Note](#12-hipaa-audit-log-retention-note)
13. [Acceptance Criteria Validation](#13-acceptance-criteria-validation)

---

## 1. Overview

PropelIQ uses PostgreSQL 16 WAL archiving combined with daily `pg_basebackup` to provide:

- **Continuous WAL archiving** — every completed WAL segment is copied to `C:\PropelIQ\WALArchive\` immediately after it is filled.
- **Daily full base backup** — a tar+gzip snapshot of the entire database cluster taken at 02:00 each day.
- **30-day retention window** — any point within the last 30 days is recoverable to the nearest second (DR-013).
- **Data Protection key ring backup** — the .NET AES key ring backing PHI encryption is backed up daily alongside the database.

**Recovery Objectives (DR-013):**

| Objective | Target |
|-----------|--------|
| RPO (Recovery Point Objective) | < 1 WAL segment (~16 MB / seconds to minutes of transactions) |
| RTO (Recovery Time Objective) | < 4 hours for full PITR (depends on WAL volume and disk speed) |
| PITR precision | Within 5 minutes of any target timestamp in the last 30 days (AC-5) |

---

## 2. Directory Structure

```
C:\PropelIQ\
├── WALArchive\              ← WAL segments (archive_command destination)
├── KeyRing\                 ← Data Protection key ring (DataProtection:KeyRingPath)
└── Backups\
    ├── DB\
    │   ├── backup_2026-05-07\   ← dated base backups (base.tar.gz, pg_wal.tar.gz)
    │   └── backup_2026-05-08\
    └── KeyRing\
        ├── keyring_2026-05-07\  ← dated key ring copies
        └── keyring_2026-05-08\

C:\PropelIQ\Scripts\         ← PowerShell scripts deployed from infra\db\scripts\
    backup-postgresql.ps1
    backup-keyring.ps1
    cleanup-old-backups.ps1
    check-archive-disk.ps1
    restore-pitr.ps1
```

**Initial directory creation (run once as Administrator):**

```powershell
New-Item -ItemType Directory -Force -Path 'C:\PropelIQ\WALArchive'
New-Item -ItemType Directory -Force -Path 'C:\PropelIQ\Backups\DB'
New-Item -ItemType Directory -Force -Path 'C:\PropelIQ\Backups\KeyRing'
New-Item -ItemType Directory -Force -Path 'C:\PropelIQ\Scripts'

# Grant the PostgreSQL service account write access to WALArchive
icacls 'C:\PropelIQ\WALArchive' /grant 'NT SERVICE\postgresql-x64-16:(OI)(CI)F'

# Restrict key ring backup directory (read: app service account + Admins only)
icacls 'C:\PropelIQ\Backups\KeyRing' /inheritance:r
icacls 'C:\PropelIQ\Backups\KeyRing' /grant 'PROPELIQ\propeliq-svc:(OI)(CI)F'
icacls 'C:\PropelIQ\Backups\KeyRing' /grant 'BUILTIN\Administrators:(OI)(CI)F'
```

---

## 3. WAL Archiving Setup

### 3.1 Apply `postgresql.conf.patch`

Merge the settings from `infra/db/postgresql.conf.patch` into the PostgreSQL data directory:

**Default location:** `C:\Program Files\PostgreSQL\16\data\postgresql.conf`

Key settings applied:

```ini
wal_level = replica
archive_mode = on
archive_command = 'copy "%p" "C:\\PropelIQ\\WALArchive\\%f"'
max_wal_size = 1GB
wal_keep_size = 512MB
checkpoint_completion_target = 0.9
```

### 3.2 Restart PostgreSQL

```powershell
Restart-Service -Name postgresql-x64-16
```

### 3.3 Verify WAL Archiving Is Active

```sql
-- Run in psql or pgAdmin
SELECT pg_walfile_name(pg_current_wal_lsn()) AS current_wal,
       pg_is_in_recovery()                   AS in_recovery,
       current_setting('archive_mode')       AS archive_mode;
```

Expected: `archive_mode = on`, `in_recovery = false`.

After some database activity, new files should appear in `C:\PropelIQ\WALArchive\`.

```powershell
# Confirm WAL segments are being archived
Get-ChildItem 'C:\PropelIQ\WALArchive\' | Sort-Object LastWriteTime -Descending | Select-Object -First 5
```

---

## 4. Daily Base Backup Job

**Script:** `C:\PropelIQ\Scripts\backup-postgresql.ps1`  
**Schedule:** Daily at **02:00**  
**Run as:** `SYSTEM` (or a dedicated service account with `REPLICATION` privilege in PostgreSQL)

### 4.1 Password Configuration

Store the PostgreSQL password in the pgpass file to allow non-interactive execution:

```
# %APPDATA%\postgresql\pgpass.conf  (for SYSTEM account: C:\Windows\System32\config\systemprofile\AppData\Roaming\postgresql\pgpass.conf)
localhost:5432:*:postgres:<password>
```

### 4.2 Manual Test Run

```powershell
& 'C:\PropelIQ\Scripts\backup-postgresql.ps1' -Verbose
```

Expected output: `Backup completed: C:\PropelIQ\Backups\DB\backup_YYYY-MM-DD`  
Windows Application Event Log: **EventId 1001, Source: PropelIQ-Backup, EntryType: Information**

### 4.3 Backup Contents

Each `backup_YYYY-MM-DD\` directory contains:

| File | Description |
|------|-------------|
| `base.tar.gz` | Compressed cluster data files |
| `pg_wal.tar.gz` | WAL files collected during backup |

---

## 5. Daily Key Ring Backup Job

**Script:** `C:\PropelIQ\Scripts\backup-keyring.ps1`  
**Schedule:** Daily at **02:15** (after DB backup)  
**Why:** The .NET Data Protection key ring (`C:\PropelIQ\KeyRing\`) holds the AES keys used by `PhiEncryptedConverter` to encrypt PHI columns (FirstName, LastName, PhoneNumber, StoragePath, FieldValue). Loss of the key ring renders all encrypted PHI permanently unreadable.

### 5.1 Manual Test Run

```powershell
& 'C:\PropelIQ\Scripts\backup-keyring.ps1' -Verbose
```

Expected output: `Key ring backed up to: C:\PropelIQ\Backups\KeyRing\keyring_YYYY-MM-DD`  
Windows Application Event Log: **EventId 1002, Source: PropelIQ-Backup, EntryType: Information**

---

## 6. 30-Day Retention Cleanup Job

**Script:** `C:\PropelIQ\Scripts\cleanup-old-backups.ps1`  
**Schedule:** Daily at **02:30** (after key ring backup)

Removes base backup directories and WAL archive segments whose `LastWriteTime` is older than 30 days. The script guards against removing all backups — if no base backup would survive, WAL pruning is skipped.

### 6.1 Manual Test Run (dry-run)

```powershell
& 'C:\PropelIQ\Scripts\cleanup-old-backups.ps1' -WhatIf
```

---

## 7. Hourly Disk Usage Alert Job

**Script:** `C:\PropelIQ\Scripts\check-archive-disk.ps1`  
**Schedule:** Hourly  
**Threshold:** 80% disk utilisation on the drive hosting `C:\PropelIQ\WALArchive\`

| EventId | EntryType | Meaning |
|---------|-----------|---------|
| 1003 | Information | Disk usage within threshold — OK |
| 2001 | Warning | Disk usage ≥ 80% — immediate action required |

Configure your monitoring tool (e.g., Windows Admin Center, SIEM) to alert on **EventId 2001, Source: PropelIQ-Backup** in the Application log.

---

## 8. Windows Task Scheduler Registration

Run the following **as Administrator** on the production server:

```powershell
# ---- Create Event Log source (one-time) ----
if (-not [System.Diagnostics.EventLog]::SourceExists('PropelIQ-Backup')) {
    New-EventLog -LogName Application -Source 'PropelIQ-Backup'
}

# ---- 1. Daily DB Backup at 02:00 ----
$Action  = New-ScheduledTaskAction -Execute 'powershell.exe' `
               -Argument '-NonInteractive -File "C:\PropelIQ\Scripts\backup-postgresql.ps1"'
$Trigger = New-ScheduledTaskTrigger -Daily -At '02:00AM'
Register-ScheduledTask -TaskName 'PropelIQ-DB-Backup' -Action $Action -Trigger $Trigger `
    -RunLevel Highest -User 'SYSTEM' -Force

# ---- 2. Daily Key Ring Backup at 02:15 ----
$KrAction  = New-ScheduledTaskAction -Execute 'powershell.exe' `
                 -Argument '-NonInteractive -File "C:\PropelIQ\Scripts\backup-keyring.ps1"'
$KrTrigger = New-ScheduledTaskTrigger -Daily -At '02:15AM'
Register-ScheduledTask -TaskName 'PropelIQ-KeyRing-Backup' -Action $KrAction -Trigger $KrTrigger `
    -RunLevel Highest -User 'SYSTEM' -Force

# ---- 3. Daily Cleanup at 02:30 ----
$ClAction  = New-ScheduledTaskAction -Execute 'powershell.exe' `
                 -Argument '-NonInteractive -File "C:\PropelIQ\Scripts\cleanup-old-backups.ps1"'
$ClTrigger = New-ScheduledTaskTrigger -Daily -At '02:30AM'
Register-ScheduledTask -TaskName 'PropelIQ-DB-Cleanup' -Action $ClAction -Trigger $ClTrigger `
    -RunLevel Highest -User 'SYSTEM' -Force

# ---- 4. Hourly Disk Check ----
$DkAction  = New-ScheduledTaskAction -Execute 'powershell.exe' `
                 -Argument '-NonInteractive -File "C:\PropelIQ\Scripts\check-archive-disk.ps1"'
$DkTrigger = New-ScheduledTaskTrigger -RepetitionInterval (New-TimeSpan -Hours 1) `
                 -Once -At (Get-Date)
Register-ScheduledTask -TaskName 'PropelIQ-WAL-DiskCheck' -Action $DkAction -Trigger $DkTrigger `
    -RunLevel Highest -User 'SYSTEM' -Force
```

### Verify Registered Tasks

```powershell
Get-ScheduledTask | Where-Object { $_.TaskName -like 'PropelIQ-*' } |
    Select-Object TaskName, State
```

---

## 9. Point-In-Time Recovery (PITR) Procedure

> **Use `restore-pitr.ps1` for guided, step-by-step execution.**  
> Always perform PITR in a **test/DR environment** before executing on production.

### 9.1 Pre-Checks

1. Identify the target recovery timestamp (UTC): `YYYY-MM-DD HH:MM:SS UTC`
2. Identify the most recent base backup created **before** the target time:
   ```powershell
   Get-ChildItem 'C:\PropelIQ\Backups\DB' -Directory |
       Where-Object { $_.Name -lt "backup_$(($TargetTime.Date).ToString('yyyy-MM-dd'))" } |
       Sort-Object Name -Descending |
       Select-Object -First 1
   ```
3. Confirm WAL segments covering the gap between the base backup and target time exist in `C:\PropelIQ\WALArchive\`.

### 9.2 Guided PITR (Dry Run)

```powershell
# Review all steps without executing any destructive actions
.\restore-pitr.ps1 `
    -TargetTime "2026-05-06 03:00:00 UTC" `
    -BackupDir  "C:\PropelIQ\Backups\DB\backup_2026-05-05"
```

### 9.3 Execute PITR (Production DR / Test Environment)

```powershell
# DESTRUCTIVE — clears the PostgreSQL data directory
.\restore-pitr.ps1 `
    -TargetTime "2026-05-06 03:00:00 UTC" `
    -BackupDir  "C:\PropelIQ\Backups\DB\backup_2026-05-05" `
    -Execute
```

### 9.4 Manual Steps (if not using the script)

1. **Stop PostgreSQL:** `Stop-Service postgresql-x64-16`
2. **Clear data directory:** `Remove-Item 'C:\Program Files\PostgreSQL\16\data\*' -Recurse -Force`
3. **Restore base backup:** `tar -xzf 'C:\PropelIQ\Backups\DB\backup_YYYY-MM-DD\base.tar.gz' -C 'C:\Program Files\PostgreSQL\16\data'`
4. **Append to `postgresql.conf`:**
   ```ini
   restore_command = 'copy "C:\\PropelIQ\\WALArchive\\%f" "%p"'
   recovery_target_time = 'YYYY-MM-DD HH:MM:SS UTC'
   recovery_target_action = 'promote'
   ```
5. **Create recovery signal:** `New-Item 'C:\Program Files\PostgreSQL\16\data\recovery.signal' -ItemType File`
6. **Start PostgreSQL:** `Start-Service postgresql-x64-16`
7. **Monitor logs** until: `database system is ready to accept connections`
8. **Verify:** `SELECT pg_is_in_recovery();` → must return `false`
9. **Clean up:** Remove the PITR settings from `postgresql.conf`, then restart.

### 9.5 Post-Recovery Schema Integrity Check

```sql
-- Confirm key tables exist
SELECT table_name
FROM information_schema.tables
WHERE table_schema = 'public'
ORDER BY table_name;

-- Confirm row counts are plausible
SELECT schemaname, relname, n_live_tup
FROM pg_stat_user_tables
ORDER BY relname;
```

---

## 10. Key Ring Rotation Procedure

The Data Protection key ring uses purpose string `PropelIQ.PHI.v1` (see `DataProtectionEncryptionService.cs`). To rotate encryption keys:

> **WARNING:** Key rotation requires re-encrypting all PHI columns. Perform during a maintenance window.

1. **Backup the current key ring** before rotation:
   ```powershell
   Copy-Item -Path 'C:\PropelIQ\KeyRing' -Destination 'C:\PropelIQ\KeyRing_pre-rotation' -Recurse
   ```

2. **Update `DataProtectionEncryptionService.cs`** — change the purpose string to `v2`:
   ```csharp
   private readonly IDataProtector _protector =
       provider.CreateProtector("PropelIQ.PHI.v2");
   ```

3. **Deploy the updated application** — the new purpose string creates a new key in the key ring. The old keys remain in the ring for decryption (unless explicitly revoked).

4. **Re-encrypt PHI columns** — run a migration or one-time script that:
   - Reads each PHI field (decrypted by `v1` keys still in ring)
   - Writes it back (encrypted by `v2` key)
   
5. **Revoke old keys** (optional, after confirming re-encryption) — remove the `v1` XML key file from `C:\PropelIQ\KeyRing\` and restart the application.

6. **Update `appsettings.json`** comment to document the rotation date.

---

## 11. Disk Alert Response Procedure

Triggered by **EventId 2001** in the Windows Application event log.

| Step | Action |
|------|--------|
| 1 | Check current WAL archive disk usage: `Get-PSDrive C` (or the archive drive) |
| 2 | Verify `cleanup-old-backups.ps1` ran successfully today (check Task Scheduler history) |
| 3 | Run cleanup manually if last run failed: `& 'C:\PropelIQ\Scripts\cleanup-old-backups.ps1'` |
| 4 | If disk is >90% and cleanup is insufficient, move archive to a secondary drive immediately |
| 5 | If archiving has halted (PostgreSQL logs `archive_command` failures), contact DBA immediately |
| 6 | Long-term: provision additional storage or reduce `RetentionDays` (minimum 7 days for PITR) |

**Why this matters:** PostgreSQL stops accepting new transactions once WAL cannot be archived (after `max_wal_size` is exhausted). A full WAL archive disk causes a production outage.

---

## 12. HIPAA Audit Log Retention Note

The 30-day backup/WAL retention window applies to the **operational PostgreSQL database**.

The **AuditLog** table (us_010/task_001) is subject to a separate 6-year retention requirement per:
- **NFR-010** — HIPAA 6-year audit retention
- **HIPAA 45 CFR §164.312(a)(2)(ii)** — Emergency access controls

AuditLog archival strategy (separate operational concern):

- AuditLog rows older than 90 days should be exported to cold storage (e.g., Azure Blob Storage — immutable tier, or AWS S3 Glacier).
- The export job is **not** covered by this runbook — it is a separate task to be implemented when NFR-010 is scheduled.
- The 30-day PITR window does NOT satisfy the 6-year HIPAA audit retention requirement on its own.

---

## 13. Acceptance Criteria Validation

| AC | Criterion | Validation Command / Evidence |
|----|-----------|-------------------------------|
| AC-4 | WAL-archiving configuration applied | `SELECT current_setting('archive_mode');` → `on` |
| AC-4 | Daily full base backup created | `Get-ChildItem 'C:\PropelIQ\Backups\DB'` — dated directory with `base.tar.gz` |
| AC-4 | WAL segments archived | `Get-ChildItem 'C:\PropelIQ\WALArchive'` — files present after activity |
| AC-4 | PITR possible within last 30 days | Continuous WAL chain from oldest base backup to `pg_current_wal_lsn()` |
| AC-5 | Simulated data loss → PITR recovery | Run `restore-pitr.ps1 -Execute` in test env; confirm `pg_is_in_recovery()` → false and schema intact |
| AC-5 | Recovery within 5 minutes of target time | PostgreSQL log: `recovery stopping before commit … at <target_time>` |
| Edge | WAL archive >80% → alert emitted | EventId 2001 in Application log; test with `-AlertThresholdPercent 1` |
| Edge | Key ring backup procedure documented | This runbook §5, §10; `backup-keyring.ps1` scheduled at 02:15 |
