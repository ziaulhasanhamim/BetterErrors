namespace BetterErrors;

/// <summary>
/// Fluent metadata, conversion, and protocol status mapping extensions for <see cref="Fault"/>.
/// </summary>
public static class FaultExtensions
{
    /// <summary>Wraps this fault in a failed void <see cref="Result"/>.</summary>
    public static Result ToResult(this Fault fault) => new(fault);

    /// <summary>Wraps this fault in a failed <see cref="Result{T}"/>.</summary>
    public static Result<T> ToResult<T>(this Fault fault) => new(fault);

    /// <summary>Returns a copy of <paramref name="fault"/> with an updated <see cref="Fault.Code"/>.</summary>
    public static TFault WithCode<TFault>(this TFault fault, ErrorCode code) where TFault : Fault
    {
        ArgumentNullException.ThrowIfNull(fault);
        return fault with { Code = code };
    }

    /// <summary>Returns a copy of <paramref name="fault"/> with an updated <see cref="Fault.Cause"/>.</summary>
    public static TFault WithCause<TFault>(this TFault fault, Fault cause) where TFault : Fault
    {
        ArgumentNullException.ThrowIfNull(fault);
        ArgumentNullException.ThrowIfNull(cause);
        return fault with { Cause = cause };
    }

    /// <summary>Returns a copy of <paramref name="fault"/> with an updated <see cref="Fault.Help"/> hint.</summary>
    public static TFault WithHelp<TFault>(this TFault fault, string help) where TFault : Fault
    {
        ArgumentNullException.ThrowIfNull(fault);
        return fault with { Help = help };
    }

    /// <summary>Returns a copy of <paramref name="fault"/> with an added or replaced metadata entry.</summary>
    public static TFault WithMetadata<TFault>(this TFault fault, string key, object? value) where TFault : Fault
    {
        ArgumentNullException.ThrowIfNull(fault);
        ArgumentException.ThrowIfNullOrEmpty(key);

        var existing = fault.Metadata;
        var dict = existing is null
            ? new Dictionary<string, object?>(1, StringComparer.Ordinal)
            : new Dictionary<string, object?>(existing, StringComparer.Ordinal);
        dict[key] = value;

        return fault with { Metadata = dict };
    }

    /// <summary>Returns a copy of <paramref name="fault"/> with added or replaced metadata entries.</summary>
    public static TFault WithMetadata<TFault>(
        this TFault fault,
        IEnumerable<KeyValuePair<string, object?>> entries) where TFault : Fault
    {
        ArgumentNullException.ThrowIfNull(fault);
        ArgumentNullException.ThrowIfNull(entries);

        var dict = fault.Metadata is null
            ? new Dictionary<string, object?>(StringComparer.Ordinal)
            : new Dictionary<string, object?>(fault.Metadata, StringComparer.Ordinal);

        foreach (var (key, value) in entries)
        {
            ArgumentException.ThrowIfNullOrEmpty(key);
            dict[key] = value;
        }

        return fault with { Metadata = dict };
    }

    /// <summary>
    /// Maps a <see cref="Fault"/>'s <see cref="Fault.Category"/> to its corresponding RFC 9457 / HTTP status code.
    /// </summary>
    public static int ToHttpStatusCode(this Fault fault)
    {
        ArgumentNullException.ThrowIfNull(fault);
        return fault.Category.ToHttpStatusCode();
    }

    /// <summary>
    /// Maps an <see cref="ErrorCategory"/> to its corresponding RFC 9457 / HTTP status code.
    /// </summary>
    public static int ToHttpStatusCode(this ErrorCategory category) => category switch
    {
        ErrorCategory.Validation => 400,
        ErrorCategory.Unauthorized => 401,
        ErrorCategory.Forbidden => 403,
        ErrorCategory.NotFound => 404,
        ErrorCategory.Timeout => 408,
        ErrorCategory.Conflict => 409,
        ErrorCategory.Precondition => 412,
        ErrorCategory.Unprocessable => 422,
        ErrorCategory.RateLimited => 429,
        ErrorCategory.Cancelled => 499,
        ErrorCategory.Dependency => 502,
        ErrorCategory.Unavailable => 503,
        ErrorCategory.Unexpected => 500,
        ErrorCategory.General => 400,
        ErrorCategory.Aggregate => 400,
        _ => 500,
    };

    /// <summary>
    /// Maps a <see cref="Fault"/>'s <see cref="Fault.Category"/> to the standard gRPC numeric status code
    /// (matching <c>google.rpc.Code</c> without taking a gRPC dependency).
    /// </summary>
    public static int ToGrpcStatusCode(this Fault fault)
    {
        ArgumentNullException.ThrowIfNull(fault);
        return fault.Category.ToGrpcStatusCode();
    }

    /// <summary>
    /// Maps an <see cref="ErrorCategory"/> to the standard gRPC numeric status code (<c>google.rpc.Code</c>).
    /// </summary>
    public static int ToGrpcStatusCode(this ErrorCategory category) => category switch
    {
        ErrorCategory.Cancelled => 1,      // CANCELLED
        ErrorCategory.Validation => 3,     // INVALID_ARGUMENT
        ErrorCategory.Unprocessable => 3,  // INVALID_ARGUMENT
        ErrorCategory.Timeout => 4,        // DEADLINE_EXCEEDED
        ErrorCategory.NotFound => 5,       // NOT_FOUND
        ErrorCategory.Conflict => 6,       // ALREADY_EXISTS
        ErrorCategory.Forbidden => 7,      // PERMISSION_DENIED
        ErrorCategory.RateLimited => 8,    // RESOURCE_EXHAUSTED
        ErrorCategory.Precondition => 9,   // FAILED_PRECONDITION
        ErrorCategory.Unexpected => 13,    // INTERNAL
        ErrorCategory.Dependency => 14,    // UNAVAILABLE
        ErrorCategory.Unavailable => 14,   // UNAVAILABLE
        ErrorCategory.Unauthorized => 16,  // UNAUTHENTICATED
        _ => 2,                            // UNKNOWN
    };
}
