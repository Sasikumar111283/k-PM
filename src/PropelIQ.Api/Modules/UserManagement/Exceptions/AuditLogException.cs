namespace PropelIQ.Api.Modules.UserManagement.Exceptions;

public sealed class AuditLogException : Exception
{
    public AuditLogException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}