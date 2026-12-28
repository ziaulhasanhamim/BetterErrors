namespace BetterErrors;

/// <summary>
/// Strongly typed, ordinal-compared identifier for a <see cref="Fault"/>.
/// Supports dot-delimited hierarchies (for example, <c>"User.NotFound"</c>).
/// </summary>
public readonly struct ErrorCode : IEquatable<ErrorCode>, IComparable<ErrorCode>
{
    private readonly string? _value;

    /// <summary>Initializes a new <see cref="ErrorCode"/> from the specified value.</summary>
    public ErrorCode(string? value) => _value = string.IsNullOrWhiteSpace(value) ? null : value;

    /// <summary>Gets the underlying string value, or <see cref="string.Empty"/> when empty.</summary>
    public string Value => _value ?? string.Empty;

    /// <summary>Gets a value indicating whether this code is empty or default.</summary>
    public bool IsEmpty => string.IsNullOrEmpty(_value);

    /// <summary>
    /// Gets the segment before the first <c>'.'</c>, or the full value if no delimiter is present.
    /// </summary>
    public string CategoryPrefix
    {
        get
        {
            if (string.IsNullOrEmpty(_value))
            {
                return string.Empty;
            }

            var dotIndex = _value.IndexOf('.');
            return dotIndex >= 0 ? _value[..dotIndex] : _value;
        }
    }

    public static readonly ErrorCode Empty = default;
    public static readonly ErrorCode General = new("Error.General");
    public static readonly ErrorCode Validation = new("Error.Validation");
    public static readonly ErrorCode NotFound = new("Error.NotFound");
    public static readonly ErrorCode Conflict = new("Error.Conflict");
    public static readonly ErrorCode Unauthorized = new("Error.Unauthorized");
    public static readonly ErrorCode Forbidden = new("Error.Forbidden");
    public static readonly ErrorCode Timeout = new("Error.Timeout");
    public static readonly ErrorCode Unavailable = new("Error.Unavailable");
    public static readonly ErrorCode RateLimited = new("Error.RateLimited");
    public static readonly ErrorCode Precondition = new("Error.Precondition");
    public static readonly ErrorCode Unprocessable = new("Error.Unprocessable");
    public static readonly ErrorCode Cancelled = new("Error.Cancelled");
    public static readonly ErrorCode Dependency = new("Error.Dependency");
    public static readonly ErrorCode Unexpected = new("Error.Unexpected");
    public static readonly ErrorCode Aggregate = new("Error.Aggregate");

    /// <summary>Creates a non-empty <see cref="ErrorCode"/>, throwing if null or whitespace.</summary>
    public static ErrorCode From(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        return new ErrorCode(value);
    }

    /// <summary>Attempts to parse a non-whitespace string into an <see cref="ErrorCode"/>.</summary>
    public static bool TryParse(string? value, out ErrorCode code)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            code = default;
            return false;
        }

        code = new ErrorCode(value);
        return true;
    }

    public bool Equals(ErrorCode other) => string.Equals(_value, other._value, StringComparison.Ordinal);

    public override bool Equals(object? obj) => obj is ErrorCode other && Equals(other);

    public override int GetHashCode() => _value is null ? 0 : StringComparer.Ordinal.GetHashCode(_value);

    public int CompareTo(ErrorCode other) => string.CompareOrdinal(_value, other._value);

    public override string ToString() => Value;

    public static bool operator ==(ErrorCode left, ErrorCode right) => left.Equals(right);

    public static bool operator !=(ErrorCode left, ErrorCode right) => !left.Equals(right);

    public static bool operator <(ErrorCode left, ErrorCode right) => left.CompareTo(right) < 0;

    public static bool operator <=(ErrorCode left, ErrorCode right) => left.CompareTo(right) <= 0;

    public static bool operator >(ErrorCode left, ErrorCode right) => left.CompareTo(right) > 0;

    public static bool operator >=(ErrorCode left, ErrorCode right) => left.CompareTo(right) >= 0;

    public static implicit operator ErrorCode(string? value) => new(value);

    public static implicit operator string(ErrorCode code) => code.Value;
}
