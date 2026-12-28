using System.Collections.Immutable;

namespace BetterErrors;

/// <summary>
/// Represents one or more input or domain validation failures (HTTP 400 / gRPC InvalidArgument).
/// </summary>
public sealed record ValidationError : Fault
{
    public ValidationError(string message, ImmutableArray<FieldError> errors, ErrorCode? code = null)
        : base(message, code is { IsEmpty: false } c ? c : ErrorCode.Validation)
    {
        Errors = errors.IsDefault ? [] : errors;
    }

    public ValidationError(string message, IEnumerable<FieldError> errors, ErrorCode? code = null)
        : this(message, errors is null ? [] : [.. errors], code)
    {
    }

    public ValidationError(string message, ErrorCode? code = null)
        : this(message, [], code)
    {
    }

    /// <summary>Gets the immutable snapshot of field-level validation errors.</summary>
    public ImmutableArray<FieldError> Errors { get; init; }

    public override ErrorCategory Category => ErrorCategory.Validation;

    /// <summary>Creates a <see cref="ValidationError"/> targeting a single field.</summary>
    public static ValidationError ForField(string field, string message, ErrorCode? code = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(field);
        var resolvedCode = code is { IsEmpty: false } c ? c : ErrorCode.Validation;
        return new ValidationError(message, [new FieldError(field, message, resolvedCode)], resolvedCode);
    }
}
