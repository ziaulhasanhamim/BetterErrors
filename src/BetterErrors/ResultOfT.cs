using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace BetterErrors;

/// <summary>
/// Zero-boxing C# 15 discriminated union representing either a success value of type <typeparamref name="T"/>
/// or a failure <see cref="Fault"/>.
/// <para>
/// Uses a compact 2-field <c>SuccessSentinel</c> layout: 16 bytes for primitives/references and
/// 24 bytes for 16-byte structs (<see cref="Guid"/>, <see cref="decimal"/>, <see cref="DateTimeOffset"/>).
/// </para>
/// <para>
/// <c>default(Result&lt;T&gt;)</c> is safely uninitialized (<see cref="IsUninitialized"/> is <c>true</c>,
/// <see cref="HasValue"/> is <c>false</c>, <see cref="IsSuccess"/> is <c>false</c>, <see cref="IsFailure"/> is <c>false</c>).
/// </para>
/// </summary>
[Union]
public readonly struct Result<T> : IUnion, IEquatable<Result<T>>
{
    private readonly Fault? _errorOrSentinel;
    private readonly T? _value;

    /// <summary>Initializes a successful <see cref="Result{T}"/> carrying <paramref name="value"/>.</summary>
    public Result(T value)
    {
        _errorOrSentinel = ResultSentinels.Success;
        _value = value;
    }

    /// <summary>Initializes a failed <see cref="Result{T}"/> carrying <paramref name="error"/>.</summary>
    public Result(Fault error)
    {
        ArgumentNullException.ThrowIfNull(error);
        if (ReferenceEquals(error, ResultSentinels.Success))
        {
            throw new ArgumentException("Reserved internal sentinel cannot be used as a fault.", nameof(error));
        }

        _errorOrSentinel = error;
        _value = default;
    }

    /// <summary>Gets a value indicating whether this result has been initialized (success or failure).</summary>
    public bool HasValue => _errorOrSentinel is not null;

    /// <summary>Gets a value indicating whether this result is <c>default(Result&lt;T&gt;)</c>.</summary>
    public bool IsUninitialized => _errorOrSentinel is null;

    /// <summary>Gets a value indicating whether this result holds a success value.</summary>
    public bool IsSuccess => ReferenceEquals(_errorOrSentinel, ResultSentinels.Success);

    /// <summary>Gets a value indicating whether this result holds a failure <see cref="Fault"/>.</summary>
    public bool IsFailure => _errorOrSentinel is not null && !ReferenceEquals(_errorOrSentinel, ResultSentinels.Success);

    /// <summary>Gets the failure <see cref="Fault"/>, or throws <see cref="InvalidOperationException"/> if not a failure.</summary>
    public Fault Error => IsFailure
        ? _errorOrSentinel!
        : throw CreateNotFailureException();

    /// <summary>
    /// Required by C# 15 <see cref="IUnion"/>. Use <see cref="GetValue"/>, <see cref="TryGetValue(out T)"/>,
    /// <see cref="ValueOr(T)"/>, or C# 15 pattern matching to avoid boxing value types.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public object? Value => IsSuccess ? _value : _errorOrSentinel;

    /// <summary>Gets the success value, or throws <see cref="InvalidOperationException"/> if not a success.</summary>
    public T GetValue() => IsSuccess
        ? _value!
        : throw CreateNotSuccessException();

    /// <summary>Returns the success value if present; otherwise returns <paramref name="fallback"/>.</summary>
    public T ValueOr(T fallback) => IsSuccess ? _value! : fallback;

    /// <summary>Returns the success value if present; otherwise invokes <paramref name="fallback"/> with the failure fault.</summary>
    public T ValueOr(Func<Fault, T> fallback)
    {
        ArgumentNullException.ThrowIfNull(fallback);

        if (IsSuccess)
        {
            return _value!;
        }

        if (IsFailure)
        {
            return fallback(_errorOrSentinel!);
        }

        throw CreateUninitializedException();
    }

    /// <summary>Returns the success value if present; otherwise invokes stateless <paramref name="fallback"/> with <paramref name="state"/> and the failure fault.</summary>
    public T ValueOr<TState>(TState state, Func<TState, Fault, T> fallback)
    {
        ArgumentNullException.ThrowIfNull(fallback);

        if (IsSuccess)
        {
            return _value!;
        }

        if (IsFailure)
        {
            return fallback(state, _errorOrSentinel!);
        }

        throw CreateUninitializedException();
    }

    /// <summary>Returns the success value if present; otherwise returns <c>default(T)</c>.</summary>
    public T? ValueOrDefault() => IsSuccess ? _value : default;

    /// <summary>Attempts to extract the success value (used by C# 15 union pattern matching).</summary>
    public bool TryGetValue([MaybeNullWhen(false)] out T value)
    {
        if (IsSuccess)
        {
            value = _value!;
            return true;
        }

        value = default;
        return false;
    }

    /// <summary>Attempts to extract the failure <see cref="Fault"/> (used by C# 15 union pattern matching).</summary>
    public bool TryGetValue([NotNullWhen(true)] out Fault? error) => TryGetError(out error);

    /// <summary>Attempts to extract the failure <see cref="Fault"/> unambiguously.</summary>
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

    /// <summary>Deconstructs this result into its success flag, optional value, and optional fault.</summary>
    public void Deconstruct(out bool isSuccess, [MaybeNullWhen(false)] out T value, out Fault? error)
    {
        if (IsSuccess)
        {
            isSuccess = true;
            value = _value!;
            error = null;
            return;
        }

        if (IsFailure)
        {
            isSuccess = false;
            value = default!;
            error = _errorOrSentinel;
            return;
        }

        throw CreateUninitializedException();
    }

    public TOut Match<TOut>(Func<T, TOut> onSuccess, Func<Fault, TOut> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);

        if (IsSuccess)
        {
            return onSuccess(_value!);
        }

        if (IsFailure)
        {
            return onFailure(_errorOrSentinel!);
        }

        throw CreateUninitializedException();
    }

    public TOut Match<TState, TOut>(TState state, Func<TState, T, TOut> onSuccess, Func<TState, Fault, TOut> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);

        if (IsSuccess)
        {
            return onSuccess(state, _value!);
        }

        if (IsFailure)
        {
            return onFailure(state, _errorOrSentinel!);
        }

        throw CreateUninitializedException();
    }

    public void Switch(Action<T> onSuccess, Action<Fault> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);

        if (IsSuccess)
        {
            onSuccess(_value!);
            return;
        }

        if (IsFailure)
        {
            onFailure(_errorOrSentinel!);
            return;
        }

        throw CreateUninitializedException();
    }

    public void Switch<TState>(TState state, Action<TState, T> onSuccess, Action<TState, Fault> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);

        if (IsSuccess)
        {
            onSuccess(state, _value!);
            return;
        }

        if (IsFailure)
        {
            onFailure(state, _errorOrSentinel!);
            return;
        }

        throw CreateUninitializedException();
    }

    public Result<TOut> Map<TOut>(Func<T, TOut> mapper)
    {
        ArgumentNullException.ThrowIfNull(mapper);

        if (IsSuccess)
        {
            return new Result<TOut>(mapper(_value!));
        }

        if (IsFailure)
        {
            return new Result<TOut>(_errorOrSentinel!);
        }

        throw CreateUninitializedException();
    }

    public Result<TOut> Map<TState, TOut>(TState state, Func<TState, T, TOut> mapper)
    {
        ArgumentNullException.ThrowIfNull(mapper);

        if (IsSuccess)
        {
            return new Result<TOut>(mapper(state, _value!));
        }

        if (IsFailure)
        {
            return new Result<TOut>(_errorOrSentinel!);
        }

        throw CreateUninitializedException();
    }

    public Result<T> MapError(Func<Fault, Fault> mapper)
    {
        ArgumentNullException.ThrowIfNull(mapper);

        if (IsSuccess)
        {
            return this;
        }

        if (IsFailure)
        {
            return new Result<T>(mapper(_errorOrSentinel!));
        }

        throw CreateUninitializedException();
    }

    public Result<T> MapError<TState>(TState state, Func<TState, Fault, Fault> mapper)
    {
        ArgumentNullException.ThrowIfNull(mapper);

        if (IsSuccess)
        {
            return this;
        }

        if (IsFailure)
        {
            return new Result<T>(mapper(state, _errorOrSentinel!));
        }

        throw CreateUninitializedException();
    }

    public Result<TOut> Bind<TOut>(Func<T, Result<TOut>> binder)
    {
        ArgumentNullException.ThrowIfNull(binder);

        if (IsSuccess)
        {
            return binder(_value!);
        }

        if (IsFailure)
        {
            return new Result<TOut>(_errorOrSentinel!);
        }

        throw CreateUninitializedException();
    }

    public Result<TOut> Bind<TState, TOut>(TState state, Func<TState, T, Result<TOut>> binder)
    {
        ArgumentNullException.ThrowIfNull(binder);

        if (IsSuccess)
        {
            return binder(state, _value!);
        }

        if (IsFailure)
        {
            return new Result<TOut>(_errorOrSentinel!);
        }

        throw CreateUninitializedException();
    }

    public Result Bind(Func<T, Result> binder)
    {
        ArgumentNullException.ThrowIfNull(binder);

        if (IsSuccess)
        {
            return binder(_value!);
        }

        if (IsFailure)
        {
            return new Result(_errorOrSentinel!);
        }

        throw CreateUninitializedException();
    }

    public Result<T> Tap(Action<T> action)
    {
        ArgumentNullException.ThrowIfNull(action);

        if (IsSuccess)
        {
            action(_value!);
            return this;
        }

        if (IsFailure)
        {
            return this;
        }

        throw CreateUninitializedException();
    }

    public Result<T> Tap<TState>(TState state, Action<TState, T> action)
    {
        ArgumentNullException.ThrowIfNull(action);

        if (IsSuccess)
        {
            action(state, _value!);
            return this;
        }

        if (IsFailure)
        {
            return this;
        }

        throw CreateUninitializedException();
    }

    public Result<T> TapError(Action<Fault> action)
    {
        ArgumentNullException.ThrowIfNull(action);

        if (IsFailure)
        {
            action(_errorOrSentinel!);
            return this;
        }

        if (IsSuccess)
        {
            return this;
        }

        throw CreateUninitializedException();
    }

    public Result<T> TapError<TState>(TState state, Action<TState, Fault> action)
    {
        ArgumentNullException.ThrowIfNull(action);

        if (IsFailure)
        {
            action(state, _errorOrSentinel!);
            return this;
        }

        if (IsSuccess)
        {
            return this;
        }

        throw CreateUninitializedException();
    }

    public Result<T> Ensure(Func<T, bool> predicate, Fault error)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        ArgumentNullException.ThrowIfNull(error);

        if (IsSuccess)
        {
            return predicate(_value!) ? this : new Result<T>(error);
        }

        if (IsFailure)
        {
            return this;
        }

        throw CreateUninitializedException();
    }

    public Result<T> Ensure(Func<T, bool> predicate, Func<T, Fault> errorFactory)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        ArgumentNullException.ThrowIfNull(errorFactory);

        if (IsSuccess)
        {
            return predicate(_value!) ? this : new Result<T>(errorFactory(_value!));
        }

        if (IsFailure)
        {
            return this;
        }

        throw CreateUninitializedException();
    }

    public Result<T> Ensure<TState>(TState state, Func<TState, T, bool> predicate, Func<TState, T, Fault> errorFactory)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        ArgumentNullException.ThrowIfNull(errorFactory);

        if (IsSuccess)
        {
            return predicate(state, _value!) ? this : new Result<T>(errorFactory(state, _value!));
        }

        if (IsFailure)
        {
            return this;
        }

        throw CreateUninitializedException();
    }

    public Result<T> Recover(Func<Fault, T> fallback)
    {
        ArgumentNullException.ThrowIfNull(fallback);

        if (IsSuccess)
        {
            return this;
        }

        if (IsFailure)
        {
            return new Result<T>(fallback(_errorOrSentinel!));
        }

        throw CreateUninitializedException();
    }

    public Result<T> Recover(Func<Fault, Result<T>> fallback)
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

    public Result<T> OrElse(Result<T> fallback)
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

    public Result<T> OrElse(Func<Fault, Result<T>> fallback) => Recover(fallback);

    /// <summary>Discards the success value and returns a non-generic <see cref="Result"/>.</summary>
    public Result ToResult()
    {
        if (IsSuccess)
        {
            return Result.Success;
        }

        if (IsFailure)
        {
            return new Result(_errorOrSentinel!);
        }

        throw CreateUninitializedException();
    }

    /// <summary>Converts this result to a typed <see cref="Result{T, TError}"/> by mapping the failure fault.</summary>
    public Result<T, TError> ToTyped<TError>(Func<Fault, TError> mapError)
    {
        ArgumentNullException.ThrowIfNull(mapError);

        if (IsSuccess)
        {
            return new Result<T, TError>(_value!);
        }

        if (IsFailure)
        {
            return new Result<T, TError>(mapError(_errorOrSentinel!));
        }

        throw CreateUninitializedException();
    }

    public bool Equals(Result<T> other)
    {
        if (IsUninitialized)
        {
            return other.IsUninitialized;
        }

        if (IsSuccess)
        {
            return other.IsSuccess && EqualityComparer<T>.Default.Equals(_value, other._value);
        }

        return other.IsFailure && _errorOrSentinel!.Equals(other._errorOrSentinel);
    }

    public override bool Equals(object? obj) => obj is Result<T> other && Equals(other);

    public override int GetHashCode() =>
        IsUninitialized ? 0 :
        IsSuccess ? HashCode.Combine(1, _value) :
        HashCode.Combine(2, _errorOrSentinel);

    public override string ToString() =>
        IsSuccess ? $"Success({_value})" :
        IsFailure ? $"Failure({_errorOrSentinel})" :
        "Uninitialized";

    public static bool operator ==(Result<T> left, Result<T> right) => left.Equals(right);

    public static bool operator !=(Result<T> left, Result<T> right) => !left.Equals(right);

    /// <summary>Creates a successful <see cref="Result{T}"/> (always unambiguous, including when <typeparamref name="T"/> derives from <see cref="Fault"/>).</summary>
    public static Result<T> Ok(T value) => new(value);

    /// <summary>Creates a failed <see cref="Result{T}"/> (always unambiguous, including when <typeparamref name="T"/> derives from <see cref="Fault"/>).</summary>
    public static Result<T> Fail(Fault error) => new(error);

    public static implicit operator Result<T>(Fault[] errors) => new(new AggregateError(errors));

    public static implicit operator Result<T>(List<Fault> errors) => new(new AggregateError(errors));

    private InvalidOperationException CreateNotSuccessException() =>
        IsUninitialized
            ? CreateUninitializedException()
            : new InvalidOperationException($"Result<{typeof(T).Name}> represents failure: {_errorOrSentinel}");

    private InvalidOperationException CreateNotFailureException() =>
        IsUninitialized
            ? CreateUninitializedException()
            : new InvalidOperationException($"Result<{typeof(T).Name}> represents success and does not contain a fault.");

    private static InvalidOperationException CreateUninitializedException() =>
        new($"Result<{typeof(T).Name}> is uninitialized (default). Use Result.Ok(value) or Result.Fail<{typeof(T).Name}>(fault).");
}
