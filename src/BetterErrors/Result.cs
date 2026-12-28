using System.Collections.Immutable;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace BetterErrors;

/// <summary>
/// Zero-boxing, 8-byte C# 15 discriminated union representing either success (<see cref="Unit"/>)
/// or failure (<see cref="Fault"/>).
/// <para>
/// <c>default(Result)</c> is safely represented as uninitialized (<see cref="IsUninitialized"/> is <c>true</c>,
/// <see cref="HasValue"/> is <c>false</c>, <see cref="IsSuccess"/> is <c>false</c>, <see cref="IsFailure"/> is <c>false</c>).
/// </para>
/// </summary>
[Union]
public readonly struct Result : IUnion, IEquatable<Result>
{
    private readonly Fault? _errorOrSentinel;

    /// <summary>Initializes a successful <see cref="Result"/>.</summary>
    public Result(Unit _) => _errorOrSentinel = ResultSentinels.Success;

    /// <summary>Initializes a failed <see cref="Result"/>.</summary>
    public Result(Fault error)
    {
        ArgumentNullException.ThrowIfNull(error);
        if (ReferenceEquals(error, ResultSentinels.Success))
        {
            throw new ArgumentException("Reserved internal sentinel cannot be used as a fault.", nameof(error));
        }

        _errorOrSentinel = error;
    }

    /// <summary>A pre-allocated successful <see cref="Result"/>.</summary>
    public static readonly Result Success = new(Unit.Value);

    /// <summary>Gets a value indicating whether this result has been initialized (success or failure).</summary>
    public bool HasValue => _errorOrSentinel is not null;

    /// <summary>Gets a value indicating whether this result is <c>default(Result)</c> (neither success nor failure).</summary>
    public bool IsUninitialized => _errorOrSentinel is null;

    /// <summary>Gets a value indicating whether this result represents success.</summary>
    public bool IsSuccess => ReferenceEquals(_errorOrSentinel, ResultSentinels.Success);

    /// <summary>Gets a value indicating whether this result represents failure.</summary>
    public bool IsFailure => _errorOrSentinel is not null && !ReferenceEquals(_errorOrSentinel, ResultSentinels.Success);

    /// <summary>Gets the failure <see cref="Fault"/>, or throws <see cref="InvalidOperationException"/> if not a failure.</summary>
    public Fault Error => IsFailure
        ? _errorOrSentinel!
        : throw CreateNotFailureException();

    /// <summary>
    /// Required by C# 15 <see cref="IUnion"/>. Prefer pattern matching or <see cref="TryGetError(out Fault?)"/>
    /// to avoid boxing <see cref="Unit"/>.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public object? Value => IsSuccess ? Unit.Value : _errorOrSentinel;

    /// <summary>Attempts to extract the <see cref="Unit"/> success value (used by C# 15 union pattern matching).</summary>
    public bool TryGetValue(out Unit value)
    {
        value = default;
        return IsSuccess;
    }

    /// <summary>Attempts to extract the failure <see cref="Fault"/> (used by C# 15 union pattern matching).</summary>
    public bool TryGetValue([NotNullWhen(true)] out Fault? error) => TryGetError(out error);

    /// <summary>Attempts to extract the failure <see cref="Fault"/> without ambiguity with <see cref="Unit"/>.</summary>
    public bool TryGetError([NotNullWhen(true)] out Fault? error)
    {
        if (IsFailure)
        {
            error = _errorOrSentinel!;
            return true;
        }

        error = null;
        return false;
    }

    /// <summary>Deconstructs this result into its success flag and optional failure fault.</summary>
    public void Deconstruct(out bool isSuccess, out Fault? error)
    {
        if (IsSuccess)
        {
            isSuccess = true;
            error = null;
            return;
        }

        if (IsFailure)
        {
            isSuccess = false;
            error = _errorOrSentinel;
            return;
        }

        throw CreateUninitializedException();
    }

    /// <summary>Throws <see cref="InvalidOperationException"/> if this result is not a success.</summary>
    public void EnsureSuccess()
    {
        if (IsSuccess)
        {
            return;
        }

        if (IsFailure)
        {
            throw new InvalidOperationException($"Result failed: {_errorOrSentinel}");
        }

        throw CreateUninitializedException();
    }

    public TOut Match<TOut>(Func<TOut> onSuccess, Func<Fault, TOut> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);

        if (IsSuccess)
        {
            return onSuccess();
        }

        if (IsFailure)
        {
            return onFailure(_errorOrSentinel!);
        }

        throw CreateUninitializedException();
    }

    public TOut Match<TState, TOut>(TState state, Func<TState, TOut> onSuccess, Func<TState, Fault, TOut> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);

        if (IsSuccess)
        {
            return onSuccess(state);
        }

        if (IsFailure)
        {
            return onFailure(state, _errorOrSentinel!);
        }

        throw CreateUninitializedException();
    }

    public void Switch(Action onSuccess, Action<Fault> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);

        if (IsSuccess)
        {
            onSuccess();
            return;
        }

        if (IsFailure)
        {
            onFailure(_errorOrSentinel!);
            return;
        }

        throw CreateUninitializedException();
    }

    public void Switch<TState>(TState state, Action<TState> onSuccess, Action<TState, Fault> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);

        if (IsSuccess)
        {
            onSuccess(state);
            return;
        }

        if (IsFailure)
        {
            onFailure(state, _errorOrSentinel!);
            return;
        }

        throw CreateUninitializedException();
    }

    public Result<TOut> Map<TOut>(Func<TOut> mapper)
    {
        ArgumentNullException.ThrowIfNull(mapper);

        if (IsSuccess)
        {
            return new Result<TOut>(mapper());
        }

        if (IsFailure)
        {
            return new Result<TOut>(_errorOrSentinel!);
        }

        throw CreateUninitializedException();
    }

    public Result<TOut> Map<TState, TOut>(TState state, Func<TState, TOut> mapper)
    {
        ArgumentNullException.ThrowIfNull(mapper);

        if (IsSuccess)
        {
            return new Result<TOut>(mapper(state));
        }

        if (IsFailure)
        {
            return new Result<TOut>(_errorOrSentinel!);
        }

        throw CreateUninitializedException();
    }

    public Result Bind(Func<Result> binder)
    {
        ArgumentNullException.ThrowIfNull(binder);

        if (IsSuccess)
        {
            return binder();
        }

        if (IsFailure)
        {
            return this;
        }

        throw CreateUninitializedException();
    }

    public Result<TOut> Bind<TOut>(Func<Result<TOut>> binder)
    {
        ArgumentNullException.ThrowIfNull(binder);

        if (IsSuccess)
        {
            return binder();
        }

        if (IsFailure)
        {
            return new Result<TOut>(_errorOrSentinel!);
        }

        throw CreateUninitializedException();
    }

    public Result MapError(Func<Fault, Fault> mapper)
    {
        ArgumentNullException.ThrowIfNull(mapper);

        if (IsSuccess)
        {
            return this;
        }

        if (IsFailure)
        {
            return new Result(mapper(_errorOrSentinel!));
        }

        throw CreateUninitializedException();
    }

    public Result MapError<TState>(TState state, Func<TState, Fault, Fault> mapper)
    {
        ArgumentNullException.ThrowIfNull(mapper);

        if (IsSuccess)
        {
            return this;
        }

        if (IsFailure)
        {
            return new Result(mapper(state, _errorOrSentinel!));
        }

        throw CreateUninitializedException();
    }

    public Result Tap(Action onSuccess)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);

        if (IsSuccess)
        {
            onSuccess();
            return this;
        }

        if (IsFailure)
        {
            return this;
        }

        throw CreateUninitializedException();
    }

    public Result TapError(Action<Fault> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onFailure);

        if (IsFailure)
        {
            onFailure(_errorOrSentinel!);
            return this;
        }

        if (IsSuccess)
        {
            return this;
        }

        throw CreateUninitializedException();
    }

    public Result Recover(Func<Fault, Result> fallback)
    {
        ArgumentNullException.ThrowIfNull(fallback);

        if (IsSuccess)
        {
            return this;
        }

        if (IsFailure)
        {
            return fallback(_errorOrSentinel!);
        }

        throw CreateUninitializedException();
    }

    public Result OrElse(Result fallback)
    {
        if (IsSuccess)
        {
            return this;
        }

        if (IsFailure)
        {
            return fallback;
        }

        throw CreateUninitializedException();
    }

    public Result OrElse(Func<Fault, Result> fallback) => Recover(fallback);

    /// <summary>Promotes this void result into a <see cref="Result{T}"/> carrying <paramref name="value"/> on success.</summary>
    public Result<T> ToResult<T>(T value)
    {
        if (IsSuccess)
        {
            return new Result<T>(value);
        }

        if (IsFailure)
        {
            return new Result<T>(_errorOrSentinel!);
        }

        throw CreateUninitializedException();
    }

    public bool Equals(Result other) =>
        _errorOrSentinel is null
            ? other._errorOrSentinel is null
            : other._errorOrSentinel is not null &&
              (ReferenceEquals(_errorOrSentinel, other._errorOrSentinel) ||
               (!ReferenceEquals(_errorOrSentinel, ResultSentinels.Success) &&
                !ReferenceEquals(other._errorOrSentinel, ResultSentinels.Success) &&
                _errorOrSentinel.Equals(other._errorOrSentinel)));

    public override bool Equals(object? obj) => obj is Result other && Equals(other);

    public override int GetHashCode() =>
        _errorOrSentinel is null ? 0 :
        ReferenceEquals(_errorOrSentinel, ResultSentinels.Success) ? 1 :
        _errorOrSentinel.GetHashCode();

    public override string ToString() =>
        IsSuccess ? "Success" :
        IsFailure ? $"Failure({_errorOrSentinel})" :
        "Uninitialized";

    public static bool operator ==(Result left, Result right) => left.Equals(right);

    public static bool operator !=(Result left, Result right) => !left.Equals(right);

    public static implicit operator Result(Fault[] errors) => new(new AggregateError(errors));

    public static implicit operator Result(List<Fault> errors) => new(new AggregateError(errors));

    // ---- Static Factory & Combinator Methods ----

    public static Result Ok() => Success;

    public static Result<T> Ok<T>(T value) => new(value);

    public static Result<T, TError> Ok<T, TError>(T value) => new(value);

    public static Result Fail(Fault error) => new(error);

    public static Result<T> Fail<T>(Fault error) => new(error);

    public static Result<T, TError> Fail<T, TError>(TError error) => new(error);

    /// <summary>Executes <paramref name="action"/> and converts any thrown exception into a failed <see cref="Result"/>.</summary>
    public static Result Try(Action action, Func<Exception, Fault>? map = null)
    {
        ArgumentNullException.ThrowIfNull(action);

        try
        {
            action();
            return Success;
        }
        catch (Exception ex)
        {
            return new Result(map is not null ? map(ex) : BetterErrors.Error.FromException(ex));
        }
    }

    /// <summary>Executes <paramref name="func"/> and converts any thrown exception into a failed <see cref="Result{T}"/>.</summary>
    public static Result<T> Try<T>(Func<T> func, Func<Exception, Fault>? map = null)
    {
        ArgumentNullException.ThrowIfNull(func);

        try
        {
            return new Result<T>(func());
        }
        catch (Exception ex)
        {
            return new Result<T>(map is not null ? map(ex) : BetterErrors.Error.FromException(ex));
        }
    }

    /// <summary>Asynchronously executes <paramref name="action"/> and captures any thrown exception as a <see cref="Fault"/>.</summary>
    public static async Task<Result> TryAsync(Func<Task> action, Func<Exception, Fault>? map = null)
    {
        ArgumentNullException.ThrowIfNull(action);

        try
        {
            await action().ConfigureAwait(false);
            return Success;
        }
        catch (Exception ex)
        {
            return new Result(map is not null ? map(ex) : BetterErrors.Error.FromException(ex));
        }
    }

    /// <summary>Asynchronously executes <paramref name="func"/> and captures any thrown exception as a <see cref="Fault"/>.</summary>
    public static async Task<Result<T>> TryAsync<T>(Func<Task<T>> func, Func<Exception, Fault>? map = null)
    {
        ArgumentNullException.ThrowIfNull(func);

        try
        {
            var value = await func().ConfigureAwait(false);
            return new Result<T>(value);
        }
        catch (Exception ex)
        {
            return new Result<T>(map is not null ? map(ex) : BetterErrors.Error.FromException(ex));
        }
    }

    /// <summary>Asynchronously executes a <see cref="ValueTask"/> action and captures any thrown exception as a <see cref="Fault"/>.</summary>
    public static async ValueTask<Result> TryValueAsync(Func<ValueTask> action, Func<Exception, Fault>? map = null)
    {
        ArgumentNullException.ThrowIfNull(action);

        try
        {
            await action().ConfigureAwait(false);
            return Success;
        }
        catch (Exception ex)
        {
            return new Result(map is not null ? map(ex) : BetterErrors.Error.FromException(ex));
        }
    }

    /// <summary>Asynchronously executes a <see cref="ValueTask{T}"/> function and captures any thrown exception as a <see cref="Fault"/>.</summary>
    public static async ValueTask<Result<T>> TryValueAsync<T>(Func<ValueTask<T>> func, Func<Exception, Fault>? map = null)
    {
        ArgumentNullException.ThrowIfNull(func);

        try
        {
            var value = await func().ConfigureAwait(false);
            return new Result<T>(value);
        }
        catch (Exception ex)
        {
            return new Result<T>(map is not null ? map(ex) : BetterErrors.Error.FromException(ex));
        }
    }

    /// <summary>
    /// Combines multiple results, returning <see cref="Success"/> if all succeed, the single <see cref="Fault"/>
    /// if exactly one fails, or an <see cref="AggregateError"/> if multiple fail.
    /// </summary>
    public static Result Combine(params ReadOnlySpan<Result> results)
    {
        Fault? firstError = null;
        ImmutableArray<Fault>.Builder? multiple = null;

        for (var i = 0; i < results.Length; i++)
        {
            var current = results[i];
            if (current.IsUninitialized)
            {
                throw CreateUninitializedException();
            }

            if (!current.IsFailure)
            {
                continue;
            }

            if (firstError is null)
            {
                firstError = current._errorOrSentinel!;
            }
            else
            {
                if (multiple is null)
                {
                    multiple = ImmutableArray.CreateBuilder<Fault>();
                    multiple.Add(firstError);
                }

                multiple.Add(current._errorOrSentinel!);
            }
        }

        if (multiple is not null)
        {
            return new Result(new AggregateError(multiple.ToImmutable()));
        }

        return firstError is not null ? new Result(firstError) : Success;
    }

    /// <summary>Combines a sequence of results into a single <see cref="Result"/>.</summary>
    public static Result Combine(IEnumerable<Result> results)
    {
        ArgumentNullException.ThrowIfNull(results);

        Fault? firstError = null;
        ImmutableArray<Fault>.Builder? multiple = null;

        foreach (var current in results)
        {
            if (current.IsUninitialized)
            {
                throw CreateUninitializedException();
            }

            if (!current.IsFailure)
            {
                continue;
            }

            if (firstError is null)
            {
                firstError = current._errorOrSentinel!;
            }
            else
            {
                if (multiple is null)
                {
                    multiple = ImmutableArray.CreateBuilder<Fault>();
                    multiple.Add(firstError);
                }

                multiple.Add(current._errorOrSentinel!);
            }
        }

        if (multiple is not null)
        {
            return new Result(new AggregateError(multiple.ToImmutable()));
        }

        return firstError is not null ? new Result(firstError) : Success;
    }

    /// <summary>Returns the first failing result in <paramref name="results"/>, or <see cref="Success"/> if all succeed.</summary>
    public static Result FirstFailure(params ReadOnlySpan<Result> results)
    {
        for (var i = 0; i < results.Length; i++)
        {
            var current = results[i];
            if (current.IsUninitialized)
            {
                throw CreateUninitializedException();
            }

            if (current.IsFailure)
            {
                return current;
            }
        }

        return Success;
    }

    /// <summary>Returns the first failing result in <paramref name="results"/>, or <see cref="Success"/> if all succeed.</summary>
    public static Result FirstFailure(IEnumerable<Result> results)
    {
        ArgumentNullException.ThrowIfNull(results);

        foreach (var current in results)
        {
            if (current.IsUninitialized)
            {
                throw CreateUninitializedException();
            }

            if (current.IsFailure)
            {
                return current;
            }
        }

        return Success;
    }

    private InvalidOperationException CreateNotFailureException() =>
        IsUninitialized
            ? CreateUninitializedException()
            : new InvalidOperationException("Result represents success and does not contain a fault.");

    private static InvalidOperationException CreateUninitializedException() =>
        new("Result is uninitialized (default). Use Result.Ok(), Result.Success, or Result.Fail(fault).");
}
