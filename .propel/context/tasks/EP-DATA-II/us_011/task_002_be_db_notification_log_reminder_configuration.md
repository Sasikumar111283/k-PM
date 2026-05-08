---
title: "Task 002 – NotificationLog + ReminderConfiguration Entities + Unique Constraint + Migrations"
task_id: "task_002"
story_id: "us_011"
epic: "EP-DATA-II"
layer: "Backend / Database"
status: "In Progress"
estimated_effort_hours: 4
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_011 — InsuranceRecord + NotificationLog + ReminderConfiguration Entities
- **Story Location:** .propel/context/tasks/EP-DATA-II/us_011/us_011.md
- **Acceptance Criteria:**
  - AC-2: EF Core migration for NotificationLog applied → `NotificationLogs` table contains: `NotificationId` (UUID PK), `AppointmentId` (FK → Appointments, RESTRICT), `Channel` (enum: SMS/Email), `RecipientContact`, `MessageType` (enum: Confirmation/Reminder/SwapAlert/Waitlist), `Status` (enum: Pending/Sent/Failed), `AttemptCount` (int), `LastAttemptAt` (nullable datetime).
  - AC-3: EF Core migration for ReminderConfiguration applied → `ReminderConfigurations` table contains: `ConfigId` (UUID PK), `AppointmentType` (enum: InPerson/Telehealth), `ReminderIntervalHours` (int), `Channel` (NotificationChannel enum: SMS/Email/Both), `MessageTemplate` (text), `IsActive` (bool), with a unique constraint on `(AppointmentType, ReminderIntervalHours, Channel)`.
- **Edge Cases:**
  - `NotificationLog.AppointmentId` references a cancelled appointment → FK `DeleteBehavior.Restrict` prevents cascade-delete of notification history. Notification logs are retained for audit even after appointment cancellation.
  - No `ReminderConfiguration` for an appointment type → Application notification service falls back to system defaults (72h + 24h email); logs `WARN: No ReminderConfiguration found for {AppointmentType}`. Fallback logic is in the notification service (EP-005) — not the data layer.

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

> Database entity scaffolding — no user-facing UI in this task.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core | .NET 8 LTS |
| Language | C# | 12 |
| ORM | Entity Framework Core | 8.x |
| DB Provider | Npgsql.EntityFrameworkCore.PostgreSQL | 8.x |
| Database | PostgreSQL | 16 |
| Mobile | N/A | — |
| AI/ML | N/A | — |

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
Create `NotificationLog` (DR-011) and `ReminderConfiguration` entities with EF Core configurations. Two separate migrations maintain rollback granularity. `NotificationLog` tracks every SMS/email dispatch attempt (retry count, status) for the notification adapters established in us_006/task_001. `ReminderConfiguration` stores per-appointment-type template rules with a unique composite constraint.

Key design decisions:

**NotificationLog:**
1. **`NotificationChannel` enum** — `SMS = 0, Email = 1`. Shared enum reused by both `NotificationLog.Channel` and `ReminderConfiguration.Channel`. Defined once in `Modules/Notifications/Enums/`.
2. **`MessageType` enum** — `Confirmation = 0, Reminder = 1, SwapAlert = 2, Waitlist = 3`. Maps directly to the notification adapter's dispatch scenarios.
3. **`NotificationStatus` enum** — `Pending = 0, Sent = 1, Failed = 2`. Tracks the delivery lifecycle managed by `NotificationRetryPolicy` (us_006/task_001).
4. **`AppointmentId` FK with `DeleteBehavior.Restrict`** — Notification history is audit evidence; cannot be cascade-deleted when an appointment is cancelled. The application must explicitly handle notification log lifecycle (edge case).
5. **`LastAttemptAt` nullable** — Null when `Status = Pending` and no attempt has been made yet; set on every dispatch attempt.
6. **`AttemptCount` default 0** — Starts at zero; incremented by the notification retry service on each attempt.

**ReminderConfiguration:**
1. **`NotificationChannel` enum extended with `Both = 2`** — `ReminderConfiguration.Channel` supports `Both` (send SMS and Email) in addition to individual channels. The `NotificationChannel` enum therefore has a third value `Both = 2` used only by `ReminderConfiguration`.
2. **Unique composite constraint on `(AppointmentType, ReminderIntervalHours, Channel)`** — Prevents duplicate reminder rules for the same combination. The notification service queries `WHERE AppointmentType = :type AND IsActive = true ORDER BY ReminderIntervalHours` to retrieve all active reminder schedules.
3. **`AppointmentType` stored as int** — Reuses the existing `AppointmentType` enum from `Modules/Scheduling/Enums/` (InPerson=0, Telehealth=1). No new enum needed.
4. **`MessageTemplate` as `text`** — No `HasMaxLength` limit — templates may include Markdown, variable placeholders (e.g., `{{PatientName}}`), and multi-paragraph content. Max length enforced at application layer.
5. **`ReminderIntervalHours` stored as int** — Represents hours before appointment (e.g., 72 = 3 days, 24 = 1 day). The notification scheduler (Hangfire job in EP-005) reads this value.

## Dependent Tasks
- **us_007/task_002** — `Appointments` table exists (`AppointmentId` FK target for `NotificationLog`).
- **us_011/task_001** — Same-story parallel; no dependency between task_001 and task_002.
- **us_005/task_002** — `MigrationService` auto-apply configured.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | `src/PropelIQ.Api/Modules/Notifications/Enums/NotificationChannel.cs` | Backend — SMS=0, Email=1, Both=2 |
| CREATE | `src/PropelIQ.Api/Modules/Notifications/Enums/MessageType.cs` | Backend — Confirmation=0, Reminder=1, SwapAlert=2, Waitlist=3 |
| CREATE | `src/PropelIQ.Api/Modules/Notifications/Enums/NotificationStatus.cs` | Backend — Pending=0, Sent=1, Failed=2 |
| CREATE | `src/PropelIQ.Api/Modules/Notifications/Entities/NotificationLog.cs` | Backend — NotificationLog entity with all DR-011 fields |
| CREATE | `src/PropelIQ.Api/Modules/Notifications/Entities/ReminderConfiguration.cs` | Backend — ReminderConfiguration with unique composite constraint |
| CREATE | `src/PropelIQ.Api/Modules/Notifications/Configuration/NotificationLogConfiguration.cs` | Backend — IEntityTypeConfiguration: FK Restrict on AppointmentId |
| CREATE | `src/PropelIQ.Api/Modules/Notifications/Configuration/ReminderConfigurationConfiguration.cs` | Backend — IEntityTypeConfiguration: unique composite index (AppointmentType, ReminderIntervalHours, Channel) |
| MODIFY | `src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs` | Backend — Add both DbSets; register both configurations |
| CREATE | EF Core migration `AddNotificationLog` | Database — NotificationLogs table |
| CREATE | EF Core migration `AddReminderConfiguration` | Database — ReminderConfigurations table + unique composite constraint |

## Implementation Plan

1. **Create enums in `Modules/Notifications/Enums/`**
   ```csharp
   // NotificationChannel.cs
   namespace PropelIQ.Api.Modules.Notifications.Enums;
   public enum NotificationChannel { SMS = 0, Email = 1, Both = 2 }

   // MessageType.cs
   namespace PropelIQ.Api.Modules.Notifications.Enums;
   public enum MessageType { Confirmation = 0, Reminder = 1, SwapAlert = 2, Waitlist = 3 }

   // NotificationStatus.cs
   namespace PropelIQ.Api.Modules.Notifications.Enums;
   public enum NotificationStatus { Pending = 0, Sent = 1, Failed = 2 }
   ```

2. **Create `NotificationLog` entity**
   ```csharp
   // src/PropelIQ.Api/Modules/Notifications/Entities/NotificationLog.cs
   using PropelIQ.Api.Modules.Notifications.Enums;
   using PropelIQ.Api.Modules.Scheduling.Entities;

   namespace PropelIQ.Api.Modules.Notifications.Entities;

   public class NotificationLog
   {
       public Guid NotificationId { get; set; } = Guid.NewGuid();
       public Guid AppointmentId { get; set; }                   // FK → Appointments (RESTRICT)
       public NotificationChannel Channel { get; set; }
       public string RecipientContact { get; set; } = string.Empty;  // phone or email address
       public MessageType MessageType { get; set; }
       public NotificationStatus Status { get; set; } = NotificationStatus.Pending;
       public int AttemptCount { get; set; } = 0;
       public DateTime? LastAttemptAt { get; set; }              // null until first attempt

       // Navigation
       public Appointment Appointment { get; set; } = null!;
   }
   ```

3. **Create `NotificationLogConfiguration`**
   ```csharp
   // src/PropelIQ.Api/Modules/Notifications/Configuration/NotificationLogConfiguration.cs
   public class NotificationLogConfiguration : IEntityTypeConfiguration<NotificationLog>
   {
       public void Configure(EntityTypeBuilder<NotificationLog> builder)
       {
           builder.HasKey(n => n.NotificationId);

           builder.Property(n => n.NotificationId)
               .HasDefaultValueSql("gen_random_uuid()");

           builder.Property(n => n.Channel)
               .HasConversion<int>();

           builder.Property(n => n.MessageType)
               .HasConversion<int>();

           builder.Property(n => n.Status)
               .HasConversion<int>()
               .HasDefaultValue(NotificationStatus.Pending);

           builder.Property(n => n.AttemptCount)
               .HasDefaultValue(0);

           builder.Property(n => n.RecipientContact)
               .HasMaxLength(320)   // RFC 5321 max email length
               .IsRequired();

           builder.Property(n => n.LastAttemptAt)
               .IsRequired(false);

           // FK: AppointmentId → Appointments (RESTRICT — preserve notification audit history)
           builder.HasOne(n => n.Appointment)
               .WithMany()
               .HasForeignKey(n => n.AppointmentId)
               .OnDelete(DeleteBehavior.Restrict);

           // Index on AppointmentId for per-appointment notification history queries
           builder.HasIndex(n => n.AppointmentId)
               .HasDatabaseName("IX_NotificationLogs_AppointmentId");
       }
   }
   ```

4. **Create `ReminderConfiguration` entity**
   ```csharp
   // src/PropelIQ.Api/Modules/Notifications/Entities/ReminderConfiguration.cs
   using PropelIQ.Api.Modules.Notifications.Enums;
   using PropelIQ.Api.Modules.Scheduling.Enums;

   namespace PropelIQ.Api.Modules.Notifications.Entities;

   public class ReminderConfiguration
   {
       public Guid ConfigId { get; set; } = Guid.NewGuid();
       public AppointmentType AppointmentType { get; set; }    // reuse from Scheduling.Enums
       public int ReminderIntervalHours { get; set; }          // e.g., 72 = 3 days before, 24 = 1 day
       public NotificationChannel Channel { get; set; }        // SMS=0, Email=1, Both=2
       public string MessageTemplate { get; set; } = string.Empty;  // supports {{placeholders}}
       public bool IsActive { get; set; } = true;
   }
   ```

5. **Create `ReminderConfigurationConfiguration`**
   ```csharp
   // src/PropelIQ.Api/Modules/Notifications/Configuration/ReminderConfigurationConfiguration.cs
   public class ReminderConfigurationConfiguration : IEntityTypeConfiguration<ReminderConfiguration>
   {
       public void Configure(EntityTypeBuilder<ReminderConfiguration> builder)
       {
           builder.HasKey(r => r.ConfigId);

           builder.Property(r => r.ConfigId)
               .HasDefaultValueSql("gen_random_uuid()");

           builder.Property(r => r.AppointmentType)
               .HasConversion<int>();

           builder.Property(r => r.Channel)
               .HasConversion<int>();

           builder.Property(r => r.MessageTemplate)
               .HasColumnType("text")
               .IsRequired();

           builder.Property(r => r.IsActive)
               .HasDefaultValue(true);

           // Unique constraint: only one rule per (AppointmentType, ReminderIntervalHours, Channel)
           builder.HasIndex(r => new { r.AppointmentType, r.ReminderIntervalHours, r.Channel })
               .IsUnique()
               .HasDatabaseName("UX_ReminderConfigurations_Type_Interval_Channel");
       }
   }
   ```

6. **Register DbSets and configurations in `PropelIQDbContext`**
   ```csharp
   public DbSet<NotificationLog> NotificationLogs => Set<NotificationLog>();
   public DbSet<ReminderConfiguration> ReminderConfigurations => Set<ReminderConfiguration>();

   // In OnModelCreating:
   builder.ApplyConfiguration(new NotificationLogConfiguration());
   builder.ApplyConfiguration(new ReminderConfigurationConfiguration());
   ```

7. **Generate and apply migrations**
   ```bash
   dotnet ef migrations add AddNotificationLog --project src/PropelIQ.Api
   dotnet ef database update --project src/PropelIQ.Api

   dotnet ef migrations add AddReminderConfiguration --project src/PropelIQ.Api
   dotnet ef database update --project src/PropelIQ.Api
   ```

8. **Validate in psql**
   ```sql
   -- NotificationLog FK is RESTRICT
   SELECT conname, confdeltype FROM pg_constraint
   WHERE conrelid = '"NotificationLogs"'::regclass AND contype = 'f';
   -- Expected: conname=FK_NotificationLogs_Appointments_AppointmentId, confdeltype='r' (RESTRICT)

   -- ReminderConfiguration unique constraint exists
   SELECT indexname, indexdef FROM pg_indexes WHERE tablename = 'ReminderConfigurations';
   -- Expected: UX_ReminderConfigurations_Type_Interval_Channel (unique=true)

   -- Verify duplicate insert is rejected
   INSERT INTO "ReminderConfigurations" ("ConfigId","AppointmentType","ReminderIntervalHours","Channel","MessageTemplate","IsActive")
   VALUES (gen_random_uuid(), 0, 72, 1, 'Test', true);
   INSERT INTO "ReminderConfigurations" ("ConfigId","AppointmentType","ReminderIntervalHours","Channel","MessageTemplate","IsActive")
   VALUES (gen_random_uuid(), 0, 72, 1, 'Duplicate', true);
   -- Second insert expected: ERROR: duplicate key value violates unique constraint
   ```

## Current Project State
```
PropelIQ_CK_AB/
├── src/
│   └── PropelIQ.Api/
│       ├── Infrastructure/
│       │   └── Data/
│       │       └── PropelIQDbContext.cs          ← MODIFY: add DbSets + configurations
│       └── Modules/
│           ├── Notifications/                    ← CREATE
│           │   ├── Entities/
│           │   ├── Enums/
│           │   └── Configuration/
│           └── Scheduling/
│               └── Entities/
│                   └── Appointment.cs            ← from us_007 (FK target)
```

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | `Modules/Notifications/Enums/NotificationChannel.cs` | SMS=0, Email=1, Both=2 |
| CREATE | `Modules/Notifications/Enums/MessageType.cs` | Confirmation=0, Reminder=1, SwapAlert=2, Waitlist=3 |
| CREATE | `Modules/Notifications/Enums/NotificationStatus.cs` | Pending=0, Sent=1, Failed=2 |
| CREATE | `Modules/Notifications/Entities/NotificationLog.cs` | All DR-011 fields; AttemptCount default 0; LastAttemptAt nullable; AppointmentId FK |
| CREATE | `Modules/Notifications/Entities/ReminderConfiguration.cs` | AppointmentType (reuse enum), ReminderIntervalHours (int), Channel (NotificationChannel), MessageTemplate (text), IsActive |
| CREATE | `Modules/Notifications/Configuration/NotificationLogConfiguration.cs` | HasConversion<int> on 3 enums; Restrict FK on AppointmentId; IX_NotificationLogs_AppointmentId index |
| CREATE | `Modules/Notifications/Configuration/ReminderConfigurationConfiguration.cs` | Unique index UX_ReminderConfigurations_Type_Interval_Channel; HasColumnType("text") on MessageTemplate |
| MODIFY | `Infrastructure/Data/PropelIQDbContext.cs` | Add both DbSets; register both configurations |
| CREATE | EF Core migration `AddNotificationLog` | NotificationLogs table |
| CREATE | EF Core migration `AddReminderConfiguration` | ReminderConfigurations table + unique composite constraint |

## External References
- [DR-011 — NotificationLog schema](../../../docs/design.md)
- [EF Core — IsUnique index](https://learn.microsoft.com/en-us/ef/core/modeling/indexes?tabs=fluent-api#index-uniqueness)
- [PostgreSQL — RESTRICT delete behaviour](https://www.postgresql.org/docs/16/ddl-constraints.html#DDL-CONSTRAINTS-FK)
- [RFC 5321 — Maximum email address length (320)](https://www.rfc-editor.org/rfc/rfc5321)

## Build Commands
```bash
dotnet ef migrations add AddNotificationLog --project src/PropelIQ.Api
dotnet ef database update --project src/PropelIQ.Api
dotnet ef migrations add AddReminderConfiguration --project src/PropelIQ.Api
dotnet ef database update --project src/PropelIQ.Api
dotnet build src/PropelIQ.Api
```

## Implementation Validation Strategy
- [x] `dotnet build` exits code 0
- [x] `NotificationLogs` table created; FK to Appointments has `RESTRICT` delete rule *(verified in migration definition)*
- [x] `IX_NotificationLogs_AppointmentId` index exists *(verified in migration definition)*
- [x] `AttemptCount` default is 0; `LastAttemptAt` is nullable; `Status` default is 0 (Pending) *(verified in migration definition)*
- [x] `ReminderConfigurations` table created with `UX_ReminderConfigurations_Type_Interval_Channel` unique index *(verified in migration definition)*
- [ ] Duplicate insert on `(AppointmentType, ReminderIntervalHours, Channel)` raises unique constraint error *(blocked: DB update failed with `28P01` invalid credentials in current environment)*
- [x] `MessageTemplate` column type is `text` (no length limit) *(verified in migration definition)*

## Implementation Checklist
- [x] Create 3 enum files in `Modules/Notifications/Enums/`: NotificationChannel (SMS/Email/Both), MessageType (Confirmation/Reminder/SwapAlert/Waitlist), NotificationStatus (Pending/Sent/Failed)
- [x] Create `NotificationLog.cs` with all DR-011 fields: NotificationId, AppointmentId (Guid FK), Channel (NotificationChannel), RecipientContact (string), MessageType, Status (default Pending), AttemptCount (int default 0), LastAttemptAt (DateTime? nullable)
- [x] Create `NotificationLogConfiguration.cs`: HasConversion<int> on Channel/MessageType/Status; HasDefaultValue(0) on AttemptCount; IsRequired(false) on LastAttemptAt; HasOne→WithMany Restrict FK; HasIndex on AppointmentId
- [x] Create `ReminderConfiguration.cs` with: ConfigId, AppointmentType (AppointmentType enum), ReminderIntervalHours (int), Channel (NotificationChannel — includes Both), MessageTemplate (string), IsActive (bool default true)
- [x] Create `ReminderConfigurationConfiguration.cs`: HasColumnType("text") on MessageTemplate; HasDefaultValue(true) on IsActive; unique composite HasIndex on (AppointmentType, ReminderIntervalHours, Channel)
- [x] Add both `DbSet<T>` properties and both `ApplyConfiguration` calls to `PropelIQDbContext`
- [ ] Run `dotnet ef migrations add AddNotificationLog` → `dotnet ef database update` *(migration added; DB update blocked by `28P01` invalid credentials)*
- [ ] Run `dotnet ef migrations add AddReminderConfiguration` → `dotnet ef database update` *(migration added; DB update blocked by `28P01` invalid credentials)*
