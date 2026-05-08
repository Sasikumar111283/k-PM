namespace PropelIQ.Api.Modules.Insurance.Models;

public enum InsurancePreCheckStatus
{
    Verified = 0,
    Unverified = 1,
    NotFound = 2,
    NotProvided = 3,
    CheckUnavailable = 4,
}

public static class InsurancePreCheckDisclaimers
{
    public const string SoftCheckOnly =
        "This is a soft check only and does not constitute real-time eligibility verification.";
}

public sealed record InsurancePreCheckResult(
    InsurancePreCheckStatus Status,
    string StatusLabel,
    string Disclaimer,
    bool IsSoftCheckOnly,
    bool LookupTimedOut);

public static class InsurancePreCheckStatusExtensions
{
    public static string ToStatusLabel(this InsurancePreCheckStatus status)
    {
        return status switch
        {
            InsurancePreCheckStatus.Verified => "Verified",
            InsurancePreCheckStatus.Unverified => "Unverified",
            InsurancePreCheckStatus.NotFound => "Not Found",
            InsurancePreCheckStatus.NotProvided => "Not Provided",
            InsurancePreCheckStatus.CheckUnavailable => "Check Unavailable",
            _ => "Not Found",
        };
    }
}