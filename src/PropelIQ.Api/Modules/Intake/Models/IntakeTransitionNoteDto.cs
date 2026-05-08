namespace PropelIQ.Api.Modules.Intake.Models;

/// <summary>
/// Non-blocking metadata describing values that could not be mapped during
/// intake mode transitions.
/// </summary>
public sealed class IntakeTransitionNoteDto
{
    public string Code { get; init; } = string.Empty;

    public string Field { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;

    public string SourceMode { get; init; } = string.Empty;
}
