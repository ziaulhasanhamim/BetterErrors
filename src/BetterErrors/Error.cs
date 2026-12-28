namespace BetterErrors;

/// <summary>
/// Default general-purpose leaf error inheriting from <see cref="Fault"/>.
/// </summary>
public sealed record Error : Fault
{
    private const int MaxExceptionDepth = 8;

    /// <summary>Initializes a new <see cref="Error"/> with the specified message and optional code.</summary>
    public Error(string message, ErrorCode? code = null)
        : base(message, code is { IsEmpty: false } c ? c : ErrorCode.General)
    {
    }

    /// <summary>
    /// Creates an <see cref="Error"/> from an exception, capturing its type in <see cref="Fault.Metadata"/>
    /// and chaining <see cref="Exception.InnerException"/> as <see cref="Fault.Cause"/>.
    /// </summary>
    public static new Error FromException(Exception exception, ErrorCode? code = null)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return FromExceptionCore(exception, code, depth: 0);
    }

    private static Error FromExceptionCore(Exception exception, ErrorCode? code, int depth)
    {
        Fault? cause = exception.InnerException is not null && depth < MaxExceptionDepth
            ? FromExceptionCore(exception.InnerException, code: null, depth + 1)
            : null;

        return new Error(exception.Message, code is { IsEmpty: false } c ? c : ErrorCode.General)
        {
            Cause = cause,
            Metadata = new Dictionary<string, object?>(1, StringComparer.Ordinal)
            {
                ["exception.type"] = exception.GetType().FullName ?? exception.GetType().Name,
            },
        };
    }
}
