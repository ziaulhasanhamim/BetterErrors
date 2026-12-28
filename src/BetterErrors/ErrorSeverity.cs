namespace BetterErrors;

/// <summary>
/// Severity level associated with a <see cref="Fault"/>.
/// </summary>
public enum ErrorSeverity : byte
{
    Info = 0,
    Warning = 1,
    Error = 2,
    Critical = 3,
}
