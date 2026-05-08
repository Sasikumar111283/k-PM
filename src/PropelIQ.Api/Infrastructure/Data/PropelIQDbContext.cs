using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Modules.CalendarSync.Configuration;
using PropelIQ.Api.Modules.CalendarSync.Models;
using PropelIQ.Api.Infrastructure.Security;
using PropelIQ.Api.Modules.ClinicalIntelligence.Configuration;
using PropelIQ.Api.Modules.ClinicalIntelligence.Entities;
using PropelIQ.Api.Modules.Documents.Configuration;
using PropelIQ.Api.Modules.Documents.Entities;
using PropelIQ.Api.Modules.Notifications.Configuration;
using PropelIQ.Api.Modules.Notifications.Entities;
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

    public PropelIQDbContext(
        DbContextOptions<PropelIQDbContext> options,
        IEncryptionService encryptionService)
        : base(options)
    {
        _phiEncryptedConverter = new PhiEncryptedConverter(encryptionService);
        _nullablePhiEncryptedConverter = new NullablePhiEncryptedConverter(encryptionService);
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
    public DbSet<WaitlistEntry> WaitlistEntries => Set<WaitlistEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfiguration(new AppUserConfiguration(_phiEncryptedConverter, _nullablePhiEncryptedConverter));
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
        modelBuilder.ApplyConfiguration(new WaitlistEntryConfiguration());

        // Unique index on token hash — enables O(1) lookup and prevents duplicate storage
        modelBuilder.Entity<RefreshToken>()
            .HasIndex(t => t.TokenHash)
            .IsUnique();

        // Non-unique index on FamilyId — enables efficient family-wide revocation on replay
        modelBuilder.Entity<RefreshToken>()
            .HasIndex(t => t.FamilyId);
    }
}
