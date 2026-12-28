using System.Collections.Immutable;
using System.Runtime.CompilerServices;

namespace BetterErrors;

/// <summary>
/// Abstract base record for all structured domain and infrastructure errors.
/// Deriving from <see cref="Fault"/> enables implicit conversion into <see cref="Result"/>
/// and <see cref="Result{T}"/> with zero boxing.
/// </summary>
public abstract record Fault
{
    /// <summary>Initializes a new <see cref="Fault"/> with the specified message and error code.</summary>
    protected Fault(string message, ErrorCode? code = null)
    {
        Message = message ?? string.Empty;
        Code = code is { IsEmpty: false } c ? c : ErrorCode.General;
    }

    /// <summary>Gets the human-readable error message.</summary>
    public string Message { get; init; }

    /// <summary>Gets the strongly typed error code.</summary>
    public ErrorCode Code { get; init; }

    /// <summary>Gets the semantic category for this fault.</summary>
    public virtual ErrorCategory Category => ErrorCategory.General;

    /// <summary>Gets the severity level for this fault.</summary>
    public virtual ErrorSeverity Severity => ErrorSeverity.Error;

    /// <summary>Gets a value indicating whether the failed operation may succeed on retry.</summary>
    public virtual bool IsRetryable => false;

    /// <summary>Gets the optional underlying causal fault.</summary>
    public Fault? Cause { get; init; }

    /// <summary>Gets an optional actionable hint explaining how to resolve or mitigate the fault.</summary>
    public string? Help { get; init; }

    /// <summary>
    /// Gets optional structured metadata attached to this fault.
    /// <c>null</c> when no metadata has been attached (zero allocation).
    /// </summary>
    public IReadOnlyDictionary<string, object?>? Metadata { get; init; }

    /// <summary>Gets the optional opt-in caller source location.</summary>
    public SourceLocation? Source { get; init; }

    /// <summary>Returns <c>true</c> if this fault's <see cref="Code"/> matches <paramref name="errorCode"/>.</summary>
    public bool HasCode(ErrorCode errorCode) => Code == errorCode;

    /// <summary>Returns <c>true</c> if this fault or any fault in its chain is assignable to <typeparamref name="TFault"/>.</summary>
    public bool Is<TFault>() where TFault : Fault => As<TFault>() is not null;

    /// <summary>
    /// Walks this fault and its <see cref="Cause"/> chain returning the first instance of
    /// <typeparamref name="TFault"/>, or <c>null</c> if none is found.
    /// </summary>
    public virtual TFault? As<TFault>() where TFault : Fault
    {
        for (Fault? current = this; current is not null; current = current.Cause)
        {
            if (current is TFault match)
            {
                return match;
            }
        }

        return null;
    }

    /// <summary>
    /// Returns <c>true</c> if this fault or any fault in its <see cref="Cause"/> chain has
    /// the specified <paramref name="errorCode"/>.
    /// </summary>
    public virtual bool ContainsCode(ErrorCode errorCode)
    {
        for (Fault? current = this; current is not null; current = current.Cause)
        {
            if (current.Code == errorCode)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Returns a copy of this fault annotated with the caller's source location.</summary>
    public Fault WithSource(
        [CallerFilePath] string? filePath = null,
        [CallerLineNumber] int line = 0,
        [CallerMemberName] string? memberName = null) =>
        this with { Source = new SourceLocation(filePath, line, memberName) };

    /// <summary>Wraps this fault as the <see cref="Cause"/> of <paramref name="outer"/>.</summary>
    public Fault Wrap(Fault outer)
    {
        ArgumentNullException.ThrowIfNull(outer);
        return outer with { Cause = this };
    }

    /// <inheritdoc />
    public sealed override string ToString() =>
        Code.IsEmpty ? Message : $"[{Code}] {Message}";

    // ---- Static Factory Methods ----

    public static Error Error(string message, ErrorCode? code = null) =>
        new(message, code);

    public static Error FromException(Exception exception, ErrorCode? code = null) =>
        BetterErrors.Error.FromException(exception, code);

    public static NotFoundError NotFound(string message, ErrorCode? code = null, string? resource = null, object? identifier = null) =>
        new(message, code, resource, identifier);

    public static NotFoundError NotFoundFor(string resource, object? identifier = null, ErrorCode? code = null) =>
        NotFoundError.For(resource, identifier, code);

    public static ValidationError Validation(string message, ImmutableArray<FieldError> errors, ErrorCode? code = null) =>
        new(message, errors, code);

    public static ValidationError Validation(string message, IEnumerable<FieldError> errors, ErrorCode? code = null) =>
        new(message, errors, code);

    public static ValidationError Validation(string message, params ReadOnlySpan<FieldError> errors) =>
        new(message, [.. errors]);

    public static ValidationError Validation(string field, string message, ErrorCode? code = null) =>
        ValidationError.ForField(field, message, code);

    public static ConflictError Conflict(string message, ErrorCode? code = null, string? resource = null) =>
        new(message, code, resource);

    public static UnauthorizedError Unauthorized(string message = "Authentication is required.", ErrorCode? code = null) =>
        new(message, code);

    public static ForbiddenError Forbidden(string message = "You do not have permission to perform this action.", ErrorCode? code = null, string? resource = null, string? permission = null) =>
        new(message, code, resource, permission);

    public static TimeoutError Timeout(string message = "The operation timed out.", ErrorCode? code = null, TimeSpan? duration = null) =>
        new(message, code, duration);

    public static UnavailableError Unavailable(string message = "The service is temporarily unavailable.", ErrorCode? code = null, TimeSpan? retryAfter = null) =>
        new(message, code, retryAfter);

    public static RateLimitError RateLimit(string message = "Rate limit exceeded.", ErrorCode? code = null, TimeSpan? retryAfter = null, int? limit = null) =>
        new(message, code, retryAfter, limit);

    public static PreconditionError Precondition(string message, ErrorCode? code = null) =>
        new(message, code);

    public static UnprocessableError Unprocessable(string message, ErrorCode? code = null) =>
        new(message, code);

    public static CancelledError Cancelled(string message = "The operation was cancelled.", ErrorCode? code = null) =>
        new(message, code);

    public static DependencyError Dependency(string message, string? service = null, ErrorCode? code = null, Fault? cause = null) =>
        new(message, code, service) { Cause = cause };

    public static UnexpectedError Unexpected(string message = "An unexpected error occurred.", ErrorCode? code = null, Fault? cause = null) =>
        new(message, code) { Cause = cause };

    public static UnexpectedError UnexpectedFromException(Exception exception, ErrorCode? code = null) =>
        UnexpectedError.FromException(exception, code);

    public static AggregateError Aggregate(ImmutableArray<Fault> errors, string? message = null) =>
        new(errors, message);

    public static AggregateError Aggregate(IEnumerable<Fault> errors, string? message = null) =>
        new(errors, message);

    public static AggregateError Aggregate(params ReadOnlySpan<Fault> errors) =>
        new([.. errors]);
}
