namespace BetterErrors;

/// <summary>
/// High-level semantic classification of a <see cref="Fault"/>.
/// </summary>
public enum ErrorCategory : byte
{
    None = 0,
    General = 1,
    Validation = 2,
    NotFound = 3,
    Conflict = 4,
    Unauthorized = 5,
    Forbidden = 6,
    Timeout = 7,
    Unavailable = 8,
    RateLimited = 9,
    Precondition = 10,
    Unprocessable = 11,
    Cancelled = 12,
    Dependency = 13,
    Unexpected = 14,
    Aggregate = 15,
}
