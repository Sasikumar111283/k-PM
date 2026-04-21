using System.Security.Claims;
using ClinIQ.Server.Security;
using Xunit;

namespace ClinIQ.Server.Tests.Security;

public sealed class JwtRoleClaimValidatorTests
{
    [Fact]
    public void TryValidateRoleClaim_ReturnsFalse_WhenRoleClaimIsMissing()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, "user-123")
        ], "Bearer"));

        var isValid = JwtRoleClaimValidator.TryValidateRoleClaim(principal, out var failureReason);

        Assert.False(isValid);
        Assert.Equal("Missing role claim.", failureReason);
    }

    [Fact]
    public void TryValidateRoleClaim_ReturnsTrue_WhenRoleClaimExists()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, "user-123"),
            new Claim(ClaimTypes.Role, "Provider")
        ], "Bearer"));

        var isValid = JwtRoleClaimValidator.TryValidateRoleClaim(principal, out var failureReason);

        Assert.True(isValid);
        Assert.Null(failureReason);
    }
}