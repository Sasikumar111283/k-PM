using Microsoft.AspNetCore.Identity;
using PropelIQ.Api.Modules.UserManagement.Enums;

namespace PropelIQ.Api.Modules.UserManagement.Entities;

public class AppUser : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateOnly? DateOfBirth { get; set; }
    public string? BiologicalSex { get; set; }
    public string? Address { get; set; }
    public UserRole Role { get; set; } = UserRole.Patient;
    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginAt { get; set; }
    public bool EmailRemindersEnabled { get; set; } = true;
    public bool SmsRemindersEnabled { get; set; } = false;
}
