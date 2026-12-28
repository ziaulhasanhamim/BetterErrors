using System.Collections.Immutable;

namespace BetterErrors;

/// <summary>
/// Represents a collection of multiple <see cref="Fault"/> instances.
/// Unlike v1.x, <see cref="Fault.Message"/> always returns a formatted summary and never throws.
/// </summary>
public sealed record AggregateError : Fault
{
    public AggregateError(ImmutableArray<Fault> errors, string? message = null)
        : base(message ?? BuildSummaryMessage(errors), ErrorCode.Aggregate)
    {
        Errors = errors.IsDefault ? [] : errors;
    }

    public AggregateError(IEnumerable<Fault> errors, string? message = null)
        : this(errors is null ? throw new ArgumentNullException(nameof(errors)) : [.. errors], message)
    {
    }

    /// <summary>Gets the immutable snapshot of aggregated faults.</summary>
    public ImmutableArray<Fault> Errors { get; init; }

    public override ErrorCategory Category =>
        Errors.Length == 1 ? Errors[0].Category : ErrorCategory.Aggregate;

    public override ErrorSeverity Severity
    {
        get
        {
            if (Errors.IsDefaultOrEmpty)
            {
                return ErrorSeverity.Error;
            }

            var max = Errors[0].Severity;
            for (var i = 1; i < Errors.Length; i++)
            {
                var current = Errors[i].Severity;
                if (current > max)
                {
                    max = current;
                }
            }

            return max;
        }
    }

    public override bool IsRetryable
    {
        get
        {
            if (Errors.IsDefaultOrEmpty)
            {
                return false;
            }

            for (var i = 0; i < Errors.Length; i++)
            {
                if (!Errors[i].IsRetryable)
                {
                    return false;
                }
            }

            return true;
        }
    }

    /// <inheritdoc />
    public override TFault? As<TFault>() where TFault : class
    {
        if (this is TFault self)
        {
            return self;
        }

        for (var i = 0; i < Errors.Length; i++)
        {
            var found = Errors[i].As<TFault>();
            if (found is not null)
            {
                return found;
            }
        }

        return Cause?.As<TFault>();
    }

    /// <inheritdoc />
    public override bool ContainsCode(ErrorCode errorCode)
    {
        if (Code == errorCode)
        {
            return true;
        }

        for (var i = 0; i < Errors.Length; i++)
        {
            if (Errors[i].ContainsCode(errorCode))
            {
                return true;
            }
        }

        return Cause?.ContainsCode(errorCode) ?? false;
    }

    /// <summary>Returns a new <see cref="AggregateError"/> with any nested <see cref="AggregateError"/>s flattened.</summary>
    public AggregateError Flatten()
    {
        if (Errors.IsDefaultOrEmpty)
        {
            return this;
        }

        var hasNested = false;
        for (var i = 0; i < Errors.Length; i++)
        {
            if (Errors[i] is AggregateError)
            {
                hasNested = true;
                break;
            }
        }

        if (!hasNested)
        {
            return this;
        }

        var builder = ImmutableArray.CreateBuilder<Fault>(Errors.Length);
        FlattenInto(Errors, builder);
        return new AggregateError(builder.ToImmutable())
        {
            Cause = Cause,
            Help = Help,
            Metadata = Metadata,
            Source = Source,
        };
    }

    private static void FlattenInto(ImmutableArray<Fault> items, ImmutableArray<Fault>.Builder destination)
    {
        for (var i = 0; i < items.Length; i++)
        {
            if (items[i] is AggregateError nested)
            {
                FlattenInto(nested.Errors, destination);
            }
            else
            {
                destination.Add(items[i]);
            }
        }
    }

    private static string BuildSummaryMessage(ImmutableArray<Fault> errors)
    {
        if (errors.IsDefaultOrEmpty)
        {
            return "Multiple errors occurred (0).";
        }

        if (errors.Length == 1)
        {
            return errors[0].Message;
        }

        return $"{errors.Length} errors occurred. First: [{errors[0].Code}] {errors[0].Message}";
    }
}
