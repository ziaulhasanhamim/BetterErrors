namespace BetterErrors;

/// <summary>Represents a resource state conflict such as a duplicate key or version mismatch (HTTP 409).</summary>
public sealed record ConflictError : Fault
{
    public ConflictError(string message, ErrorCode? code = null, string? resource = null)
        : base(message, code is { IsEmpty: false } c ? c : ErrorCode.Conflict)
    {
        Resource = resource;
    }

    public string? Resource { get; init; }

    public override ErrorCategory Category => ErrorCategory.Conflict;
}

/// <summary>Represents a missing or invalid authentication credential error (HTTP 401).</summary>
public sealed record UnauthorizedError : Fault
{
    public UnauthorizedError(string message = "Authentication is required.", ErrorCode? code = null)
        : base(message, code is { IsEmpty: false } c ? c : ErrorCode.Unauthorized)
    {
    }

    public override ErrorCategory Category => ErrorCategory.Unauthorized;
}

/// <summary>Represents an authorization / insufficient-permissions error (HTTP 403).</summary>
public sealed record ForbiddenError : Fault
{
    public ForbiddenError(
        string message = "You do not have permission to perform this action.",
        ErrorCode? code = null,
        string? resource = null,
        string? permission = null)
        : base(message, code is { IsEmpty: false } c ? c : ErrorCode.Forbidden)
    {
        Resource = resource;
        Permission = permission;
    }

    public string? Resource { get; init; }

    public string? Permission { get; init; }

    public override ErrorCategory Category => ErrorCategory.Forbidden;
}

/// <summary>Represents an operation timeout error (HTTP 408 / retryable).</summary>
public sealed record TimeoutError : Fault
{
    public TimeoutError(string message = "The operation timed out.", ErrorCode? code = null, TimeSpan? duration = null)
        : base(message, code is { IsEmpty: false } c ? c : ErrorCode.Timeout)
    {
        Duration = duration;
    }

    public TimeSpan? Duration { get; init; }

    public override ErrorCategory Category => ErrorCategory.Timeout;

    public override bool IsRetryable => true;
}

/// <summary>Represents a transient service unavailability error (HTTP 503 / retryable).</summary>
public sealed record UnavailableError : Fault
{
    public UnavailableError(
        string message = "The service is temporarily unavailable.",
        ErrorCode? code = null,
        TimeSpan? retryAfter = null)
        : base(message, code is { IsEmpty: false } c ? c : ErrorCode.Unavailable)
    {
        RetryAfter = retryAfter;
    }

    public TimeSpan? RetryAfter { get; init; }

    public override ErrorCategory Category => ErrorCategory.Unavailable;

    public override bool IsRetryable => true;
}

/// <summary>Represents a rate limit or quota exhaustion error (HTTP 429 / retryable).</summary>
public sealed record RateLimitError : Fault
{
    public RateLimitError(
        string message = "Rate limit exceeded.",
        ErrorCode? code = null,
        TimeSpan? retryAfter = null,
        int? limit = null)
        : base(message, code is { IsEmpty: false } c ? c : ErrorCode.RateLimited)
    {
        RetryAfter = retryAfter;
        Limit = limit;
    }

    public TimeSpan? RetryAfter { get; init; }

    public int? Limit { get; init; }

    public override ErrorCategory Category => ErrorCategory.RateLimited;

    public override bool IsRetryable => true;
}

/// <summary>Represents a failed precondition such as an ETag mismatch (HTTP 412).</summary>
public sealed record PreconditionError : Fault
{
    public PreconditionError(string message, ErrorCode? code = null)
        : base(message, code is { IsEmpty: false } c ? c : ErrorCode.Precondition)
    {
    }

    public override ErrorCategory Category => ErrorCategory.Precondition;
}

/// <summary>Represents a syntactically valid request that cannot be processed semantically (HTTP 422).</summary>
public sealed record UnprocessableError : Fault
{
    public UnprocessableError(string message, ErrorCode? code = null)
        : base(message, code is { IsEmpty: false } c ? c : ErrorCode.Unprocessable)
    {
    }

    public override ErrorCategory Category => ErrorCategory.Unprocessable;
}

/// <summary>Represents a cancelled operation (HTTP 499 / gRPC Cancelled).</summary>
public sealed record CancelledError : Fault
{
    public CancelledError(string message = "The operation was cancelled.", ErrorCode? code = null)
        : base(message, code is { IsEmpty: false } c ? c : ErrorCode.Cancelled)
    {
    }

    public override ErrorCategory Category => ErrorCategory.Cancelled;

    public override ErrorSeverity Severity => ErrorSeverity.Warning;
}

/// <summary>Represents a failure returned by an upstream/external dependency (HTTP 502 / retryable).</summary>
public sealed record DependencyError : Fault
{
    public DependencyError(string message, ErrorCode? code = null, string? service = null)
        : base(message, code is { IsEmpty: false } c ? c : ErrorCode.Dependency)
    {
        Service = service;
    }

    public string? Service { get; init; }

    public override ErrorCategory Category => ErrorCategory.Dependency;

    public override bool IsRetryable => true;
}

/// <summary>Represents an unexpected internal error (HTTP 500 / critical).</summary>
public sealed record UnexpectedError : Fault
{
    private const int MaxExceptionDepth = 8;

    public UnexpectedError(string message = "An unexpected error occurred.", ErrorCode? code = null)
        : base(message, code is { IsEmpty: false } c ? c : ErrorCode.Unexpected)
    {
    }

    public override ErrorCategory Category => ErrorCategory.Unexpected;

    public override ErrorSeverity Severity => ErrorSeverity.Critical;

    /// <summary>Creates an <see cref="UnexpectedError"/> from an exception, preserving inner exceptions as <see cref="Fault.Cause"/>.</summary>
    public static new UnexpectedError FromException(Exception exception, ErrorCode? code = null)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return FromExceptionCore(exception, code, depth: 0);
    }

    private static UnexpectedError FromExceptionCore(Exception exception, ErrorCode? code, int depth)
    {
        Fault? cause = exception.InnerException is not null && depth < MaxExceptionDepth
            ? FromExceptionCore(exception.InnerException, code: null, depth + 1)
            : null;

        return new UnexpectedError(exception.Message, code is { IsEmpty: false } c ? c : ErrorCode.Unexpected)
        {
            Cause = cause,
            Metadata = new Dictionary<string, object?>(1, StringComparer.Ordinal)
            {
                ["exception.type"] = exception.GetType().FullName ?? exception.GetType().Name,
            },
        };
    }
}
