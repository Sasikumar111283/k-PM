using System.Reflection;
using ClinIQ.Server.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace ClinIQ.Server.Tests;

public sealed class RouteAuthorizationAuditTests
{
    [Fact]
    public void AllControllerActionsMustBeAuthorized()
    {
        var violations = FindUnauthorizedActions(typeof(AuthController).Assembly.GetTypes());

        Assert.True(
            violations.Count == 0,
            "Unauthenticated route detected: " + string.Join(", ", violations));
    }

    [Fact]
    public void DetectsUndecoratedControllerAction()
    {
        var violations = FindUnauthorizedActions([typeof(FakeUndecoratedController)]);

        var violation = Assert.Single(violations);
        Assert.Equal("FakeUndecoratedController.GetUnsecuredData", violation);
    }

    [Fact]
    public void IgnoresNonActionMethods()
    {
        var violations = FindUnauthorizedActions([typeof(FakeControllerWithNonActionHelper)]);

        Assert.Empty(violations);
    }

    private static List<string> FindUnauthorizedActions(IEnumerable<Type> types)
    {
        return types
            .Where(type => typeof(ControllerBase).IsAssignableFrom(type))
            .Where(type => !type.IsAbstract)
            .SelectMany(GetUnauthorizedActions)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();
    }

    private static IEnumerable<string> GetUnauthorizedActions(Type controllerType)
    {
        var controllerHasAuth = HasAuthorizationMetadata(controllerType.GetCustomAttributes(inherit: true));

        foreach (var method in controllerType.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
        {
            if (method.IsSpecialName)
                continue;

            if (method.GetCustomAttribute<NonActionAttribute>(inherit: true) is not null)
                continue;

            if (HasAuthorizationMetadata(method.GetCustomAttributes(inherit: true)) || controllerHasAuth)
                continue;

            yield return $"{controllerType.Name}.{method.Name}";
        }
    }

    private static bool HasAuthorizationMetadata(IEnumerable<object> attributes)
    {
        return attributes.Any(attribute => attribute is AuthorizeAttribute or AllowAnonymousAttribute);
    }

    private sealed class FakeUndecoratedController : ControllerBase
    {
        public IActionResult GetUnsecuredData()
        {
            return Ok();
        }
    }

    [Authorize]
    private sealed class FakeControllerWithNonActionHelper : ControllerBase
    {
        [NonAction]
        public string BuildHelperMessage()
        {
            return "helper";
        }
    }
}