namespace ClinIQ.Server.Security;

public static class AuthorizationPolicies
{
    public const string PatientOnly = "PatientOnly";
    public const string StaffOnly = "StaffOnly";
    public const string AdminOnly = "AdminOnly";
    public const string KnownRole = "KnownRole";

    public static readonly string[] SupportedRoles = ["Patient", "Staff", "Admin"];
}