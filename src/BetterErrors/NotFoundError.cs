namespace BetterErrors;

/// <summary>
/// Represents a missing resource or entity error (HTTP 404 / gRPC NotFound).
/// </summary>
public sealed record NotFoundError : Fault
{
    public NotFoundError(string message, ErrorCode? code = null, string? resource = null, object? identifier = null)
        : base(message, code is { IsEmpty: false } c ? c : ErrorCode.NotFound)
    {
        Resource = resource;
        Identifier = identifier;
    }

    /// <summary>Gets the optional resource name (for example, <c>"User"</c>).</summary>
    public string? Resource { get; init; }

    /// <summary>Gets the optional identifier used to look up the resource.</summary>
    public object? Identifier { get; init; }

    public override ErrorCategory Category => ErrorCategory.NotFound;

    /// <summary>Creates a formatted <see cref="NotFoundError"/> for a named resource and optional identifier.</summary>
    public static NotFoundError For(string resource, object? identifier = null, ErrorCode? code = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resource);
        var message = identifier is null
            ? $"{resource} was not found."
            : $"{resource} '{identifier}' was not found.";

        return new NotFoundError(message, code, resource, identifier);
    }
}
