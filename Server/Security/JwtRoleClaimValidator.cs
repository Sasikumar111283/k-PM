using System.Security.Claims;

namespace ClinIQ.Server.Security;

public static class JwtRoleClaimValidator
{
    public static bool TryValidateRoleClaim(ClaimsPrincipal? principal, out string? failureReason)
    {
        var role = principal?.FindFirst(ClaimTypes.Role)?.Value;

        if (string.IsNullOrWhiteSpace(role))
        {
            failureReason = "Missing role claim.";
            return false;
        }

        failureReason = null;
        return true;
    }
}