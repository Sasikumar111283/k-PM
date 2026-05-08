using System.ComponentModel.DataAnnotations;

namespace PropelIQ.Api.Modules.UserManagement.Models;

public sealed record SessionKeepAliveRequest(
    [Required] string RefreshToken
);
