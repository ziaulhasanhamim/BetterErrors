namespace BetterErrors;

/// <summary>
/// Represents a validation failure for a specific field or property.
/// </summary>
public readonly record struct FieldError(string Field, string Message, ErrorCode? Code = null)
{
    public override string ToString() =>
        Code is { IsEmpty: false } code
            ? $"{Field}: [{code}] {Message}"
            : $"{Field}: {Message}";
}
