namespace BetterErrors;

/// <summary>
/// Opt-in source location captured via compiler caller-info attributes.
/// </summary>
public readonly record struct SourceLocation(string? FilePath, int Line, string? MemberName)
{
    public override string ToString() =>
        string.IsNullOrEmpty(MemberName)
            ? $"{FilePath}:{Line}"
            : $"{MemberName} ({FilePath}:{Line})";
}
