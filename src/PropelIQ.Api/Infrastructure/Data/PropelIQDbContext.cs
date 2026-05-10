using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Modules.AiResilience.Configuration;
using PropelIQ.Api.Modules.AiResilience.Entities;
using PropelIQ.Api.Modules.CalendarSync.Configuration;
using PropelIQ.Api.Modules.CalendarSync.Models;
using PropelIQ.Api.Infrastructure.Security;
using PropelIQ.Api.Modules.ClinicalIntelligence.Configuration;
using PropelIQ.Api.Modules.ClinicalIntelligence.Entities;
using PropelIQ.Api.Modules.Documents.Configuration;
using PropelIQ.Api.Modules.Documents.Entities;
using PropelIQ.Api.Modules.Notifications.Configuration;
using PropelIQ.Api.Modules.Notifications.Entities;
using PropelIQ.Api.Modules.Queue.Configuration;
using PropelIQ.Api.Modules.Queue.Entities;
using PropelIQ.Api.Modules.Scheduling.Configuration;
using PropelIQ.Api.Modules.Scheduling.Entities;
using PropelIQ.Api.Modules.UserManagement.Configuration;
using PropelIQ.Api.Modules.UserManagement.Entities;
using PropelIQ.Api.Modules.Waitlist.Configuration;
using PropelIQ.Api.Modules.Waitlist.Entities;

namespace PropelIQ.Api.Infrastructure.Data;

/// <summary>
/// PropelIQ primary EF Core DbContext for all domain entities and database operations.
/// Extends IdentityDbContext to include ASP.NET Core Identity tables (AspNetUsers, AspNetRoles, etc.).
/// Configured to use PostgreSQL 16 with pgvector support for 768-dimension embeddings (Clinical BERT).
/// Entity DbSets are added progressively in later stories.
/// </summary>
public class PropelIQDbContext : IdentityDbContext<AppUser>
{
    private readonly PhiEncryptedConverter _phiEncryptedConverter;
    private readonly NullablePhiEncryptedConverter _nullablePhiEncryptedConverter;
    private readonly NullableEncryptedDateOnlyConverter _nullableEncryptedDateOnlyConverter;

    public PropelIQDbContext(
        DbContextOptions<PropelIQDbContext> options,
        IEncryptionService encryptionService)
        : base(options)
    {
        _phiEncryptedConverter = new PhiEncryptedConverter(encryptionService);
        _nullablePhiEncryptedConverter = new NullablePhiEncryptedConverter(encryptionService);
        _nullableEncryptedDateOnlyConverter = new NullableEncryptedDateOnlyConverter(encryptionService);
    }

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<SecurityAuditLog> SecurityAuditLogs => Set<SecurityAuditLog>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<NotificationLog> NotificationLogs => Set<NotificationLog>();
    public DbSet<CalendarConnection> CalendarConnections => Set<CalendarConnection>();
    public DbSet<CalendarEventReference> CalendarEventReferences => Set<CalendarEventReference>();
    public DbSet<AppointmentConfirmationDocument> AppointmentConfirmationDocuments => Set<AppointmentConfirmationDocument>();
    public DbSet<ReminderConfiguration> ReminderConfigurations => Set<ReminderConfiguration>();
    public DbSet<AppointmentSlot> AppointmentSlots => Set<AppointmentSlot>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<InsuranceRecord> InsuranceRecords => Set<InsuranceRecord>();
    public DbSet<IntakeRecord> IntakeRecords => Set<IntakeRecord>();
    public DbSet<ClinicalDocument> ClinicalDocuments => Set<ClinicalDocument>();
    public DbSet<PatientClinicalDataPoint> PatientClinicalDataPoints => Set<PatientClinicalDataPoint>();
    public DbSet<ClinicalConflict> ClinicalConflicts => Set<ClinicalConflict>();
    public DbSet<MedicalCodeSuggestion> MedicalCodeSuggestions => Set<MedicalCodeSuggestion>();
    public DbSet<AiPipelineSloMetric> AiPipelineSloMetrics => Set<AiPipelineSloMetric>();
    public DbSet<AiPipelineHealthState> AiPipelineHealthStates => Set<AiPipelineHealthState>();
    public DbSet<WaitlistEntry> WaitlistEntries => Set<WaitlistEntry>();
    public DbSet<SameDayQueueEntry> SameDayQueueEntries => Set<SameDayQueueEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfiguration(new AppUserConfiguration(_phiEncryptedConverter, _nullablePhiEncryptedConverter, _nullableEncryptedDateOnlyConverter));
        modelBuilder.ApplyConfiguration(new AuditLogConfiguration());
        modelBuilder.ApplyConfiguration(new NotificationLogConfiguration());
        modelBuilder.ApplyConfiguration(new CalendarConnectionConfiguration(_nullablePhiEncryptedConverter));
        modelBuilder.ApplyConfiguration(new CalendarEventReferenceConfiguration());
        modelBuilder.ApplyConfiguration(new AppointmentConfirmationDocumentConfiguration());
        modelBuilder.ApplyConfiguration(new ReminderConfigurationConfiguration());
        modelBuilder.ApplyConfiguration(new AppointmentSlotConfiguration());
        modelBuilder.ApplyConfiguration(new AppointmentConfiguration());
        modelBuilder.ApplyConfiguration(new InsuranceRecordConfiguration());
        modelBuilder.ApplyConfiguration(new IntakeRecordConfiguration());
        modelBuilder.ApplyConfiguration(new ClinicalDocumentConfiguration(_phiEncryptedConverter));
        modelBuilder.ApplyConfiguration(new PatientClinicalDataPointConfiguration(_phiEncryptedConverter));
        modelBuilder.ApplyConfiguration(new ClinicalConflictConfiguration());
        modelBuilder.ApplyConfiguration(new MedicalCodeSuggestionConfiguration());
        modelBuilder.ApplyConfiguration(new AiPipelineSloMetricConfiguration());
        modelBuilder.ApplyConfiguration(new AiPipelineHealthStateConfiguration());
        modelBuilder.ApplyConfiguration(new WaitlistEntryConfiguration());
        modelBuilder.ApplyConfiguration(new SameDayQueueEntryConfiguration());

        // Unique index on token hash — enables O(1) lookup and prevents duplicate storage
        modelBuilder.Entity<RefreshToken>()
            .HasIndex(t => t.TokenHash)
            .IsUnique();

        // Non-unique index on FamilyId — enables efficient family-wide revocation on replay
        modelBuilder.Entity<RefreshToken>()
            .HasIndex(t => t.FamilyId);

        // Supports efficient claim/query of queued documents ordered by upload time.
        modelBuilder.Entity<ClinicalDocument>()
            .HasIndex(d => new { d.ProcessingStatus, d.UploadedAt });

        // Ensures idempotent persistence scope per patient/source document field identity.
        modelBuilder.Entity<PatientClinicalDataPoint>()
            .HasIndex(d => new { d.PatientId, d.SourceDocumentId, d.Category, d.FieldName, d.FieldValue })
            .IsUnique();

        // Supports chunked aggregation scans by patient/category ordered by recency.
        modelBuilder.Entity<PatientClinicalDataPoint>()
            .HasIndex(d => new { d.PatientId, d.Category, d.ExtractedAt });

        // Supports canonical pointer traversals for dedup chain projection.
        modelBuilder.Entity<PatientClinicalDataPoint>()
            .HasIndex(d => new { d.PatientId, d.MergedIntoDataPointId });

        // Supports lookup of data points awaiting embedding/dedup evaluation.
        modelBuilder.Entity<PatientClinicalDataPoint>()
            .HasIndex(d => new { d.PatientId, d.IsDedupPending });

        // Prevents invalid self-referential merge pointers.
        modelBuilder.Entity<PatientClinicalDataPoint>()
            .ToTable(table => table.HasCheckConstraint(
                "CK_PatientClinicalDataPoint_NoSelfMerge",
                "\"MergedIntoDataPointId\" IS NULL OR \"MergedIntoDataPointId\" <> \"DataPointId\""));

        // Run-scoped idempotency: prevents duplicate suggestions within the same processing run.
        // Partial index (WHERE ProcessingRunId IS NOT NULL) preserves backward compatibility for legacy rows.
        modelBuilder.Entity<MedicalCodeSuggestion>()
            .HasIndex(s => new { s.PatientId, s.SourceDocumentId, s.CodeType, s.CodeValue, s.ProcessingRunId })
            .IsUnique()
            .HasFilter("\"ProcessingRunId\" IS NOT NULL")
            .HasDatabaseName("idx_medical_code_suggestion_run_dedup");

        // Supports efficient lookup of all suggestions for a patient ordered by recency.
        modelBuilder.Entity<MedicalCodeSuggestion>()
            .HasIndex(s => new { s.PatientId, s.SuggestedAt });

        // Supports staff review queue filtered by action status.
        modelBuilder.Entity<MedicalCodeSuggestion>()
            .HasIndex(s => new { s.PatientId, s.StaffAction });

        // Supports pending review queue ordered by confidence score descending (highest-confidence first).
        // Enables efficient retrieval of Pending suggestions for a patient ranked by confidence.
        modelBuilder.Entity<MedicalCodeSuggestion>()
            .HasIndex(s => new { s.PatientId, s.StaffAction, s.ConfidenceScore, s.ReviewedAt })
            .IsDescending(false, false, true, false)
            .HasDatabaseName("idx_medical_code_suggestion_staff_review");

        // Agreement-rate admin dashboard projection indexes (SCR-023 / us_045).
        // Supports efficient per-provider GroupBy aggregation for the by-staff breakdown.
        modelBuilder.Entity<MedicalCodeSuggestion>()
            .HasIndex(s => new { s.ReviewedBy, s.StaffAction })
            .HasDatabaseName("idx_medical_code_suggestion_provider_rate");

        // Supports recently-rejected slice: filters by Rejected action, ordered by ReviewedAt desc.
        modelBuilder.Entity<MedicalCodeSuggestion>()
            .HasIndex(s => new { s.StaffAction, s.ReviewedAt })
            .IsDescending(false, true)
            .HasDatabaseName("idx_medical_code_suggestion_recent_rejected");

        // Supports fast walk-in lane lookup by status and creation recency.
        modelBuilder.Entity<Appointment>()
            .HasIndex(appointment => new { appointment.Status, appointment.CreatedAt })
            .HasDatabaseName("IX_Appointments_Status_CreatedAt");

        // Supports stable ordered same-day queue retrieval by active status and creation recency.
        modelBuilder.Entity<SameDayQueueEntry>()
            .HasIndex(entry => new { entry.QueueDate, entry.Status, entry.CreatedAtUtc })
            .HasDatabaseName("IX_SameDayQueue_Date_Status_CreatedAtUtc");
    }
}
