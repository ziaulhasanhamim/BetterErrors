using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace BetterErrors;

/// <summary>
/// Zero-boxing C# 15 discriminated union representing either a success value of type <typeparamref name="T"/>
/// or a typed error of type <typeparamref name="TError"/> (including value types such as enums and structs).
/// <para>
/// <c>default(Result&lt;T, TError&gt;)</c> is safely uninitialized (<see cref="IsUninitialized"/> is <c>true</c>,
/// <see cref="HasValue"/> is <c>false</c>, <see cref="IsSuccess"/> is <c>false</c>, <see cref="IsFailure"/> is <c>false</c>).
/// </para>
/// </summary>
[Union]
public readonly struct Result<T, TError> : IUnion, IEquatable<Result<T, TError>>
{
    private const byte UninitializedState = 0;
    private const byte SuccessState = 1;
    private const byte FailureState = 2;

    private readonly byte _state;
    private readonly T? _value;
    private readonly TError? _error;

    /// <summary>Initializes a successful <see cref="Result{T, TError}"/>.</summary>
    public Result(T value)
    {
        _state = SuccessState;
        _value = value;
        _error = default;
    }

    /// <summary>Initializes a failed <see cref="Result{T, TError}"/>.</summary>
    public Result(TError error)
    {
        _state = FailureState;
        _value = default;
        _error = error;
    }

    /// <summary>Gets a value indicating whether this result has been initialized (success or failure).</summary>
    public bool HasValue => _state != UninitializedState;

    /// <summary>Gets a value indicating whether this result is <c>default(Result&lt;T, TError&gt;)</c>.</summary>
    public bool IsUninitialized => _state == UninitializedState;

    /// <summary>Gets a value indicating whether this result holds a success value.</summary>
    public bool IsSuccess => _state == SuccessState;

    /// <summary>Gets a value indicating whether this result holds a failure error.</summary>
    public bool IsFailure => _state == FailureState;

    /// <summary>Gets the failure error, or throws <see cref="InvalidOperationException"/> if not a failure.</summary>
    public TError Error => _state == FailureState
        ? _error!
        : throw CreateNotFailureException();

    /// <summary>
    /// Required by C# 15 <see cref="IUnion"/>. Use <see cref="GetValue"/>, <see cref="TryGetValue(out T)"/>,
    /// <see cref="ValueOr(T)"/>, or C# 15 pattern matching to avoid boxing value types.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public object? Value => _state switch
    {
        SuccessState => _value,
        FailureState => _error,
        _ => null,
    };

    /// <summary>Gets the success value, or throws <see cref="InvalidOperationException"/> if not a success.</summary>
    public T GetValue() => _state == SuccessState
        ? _value!
        : throw CreateNotSuccessException();

    /// <summary>Gets the failure error, or throws <see cref="InvalidOperationException"/> if not a failure.</summary>
    public TError GetError() => Error;

    /// <summary>Returns the success value if present; otherwise returns <paramref name="fallback"/>.</summary>
    public T ValueOr(T fallback) => _state == SuccessState ? _value! : fallback;

    /// <summary>Returns the success value if present; otherwise invokes <paramref name="fallback"/> with the error.</summary>
    public T ValueOr(Func<TError, T> fallback)
    {
        ArgumentNullException.ThrowIfNull(fallback);
        return _state switch
        {
            SuccessState => _value!,
            FailureState => fallback(_error!),
            _ => throw CreateUninitializedException(),
        };
    }

    /// <summary>Returns the success value if present; otherwise invokes stateless <paramref name="fallback"/>.</summary>
    public T ValueOr<TState>(TState state, Func<TState, TError, T> fallback)
    {
        ArgumentNullException.ThrowIfNull(fallback);
        return _state switch
        {
            SuccessState => _value!,
            FailureState => fallback(state, _error!),
            _ => throw CreateUninitializedException(),
        };
    }

    /// <summary>Returns the success value if present; otherwise returns <c>default(T)</c>.</summary>
    public T? ValueOrDefault() => _state == SuccessState ? _value : default;

    /// <summary>Attempts to extract the success value (used by C# 15 union pattern matching).</summary>
    public bool TryGetValue([MaybeNullWhen(false)] out T value)
    {
        if (_state == SuccessState)
        {
            value = _value!;
            return true;
        }

        value = default;
        return false;
    }

    /// <summary>Attempts to extract the failure error (used by C# 15 union pattern matching).</summary>
    public bool TryGetValue([MaybeNullWhen(false)] out TError error) => TryGetError(out error);

    /// <summary>Attempts to extract the failure error unambiguously (especially when <typeparamref name="T"/> equals <typeparamref name="TError"/>).</summary>
    public bool TryGetError([MaybeNullWhen(false)] out TError error)
    {
        if (_state == FailureState)
        {
            error = _error!;
            return true;
        }

        error = default;
        return false;
    }

    /// <summary>Deconstructs this result into its success flag, optional value, and optional error.</summary>
    public void Deconstruct(
        out bool isSuccess,
        [MaybeNullWhen(false)] out T value,
        [MaybeNullWhen(true)] out TError error)
    {
        switch (_state)
        {
            case SuccessState:
                isSuccess = true;
                value = _value!;
                error = default!;
                return;
            case FailureState:
                isSuccess = false;
                value = default!;
                error = _error!;
                return;
            default:
                throw CreateUninitializedException();
        }
    }

    public TOut Match<TOut>(Func<T, TOut> onSuccess, Func<TError, TOut> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);

        return _state switch
        {
            SuccessState => onSuccess(_value!),
            FailureState => onFailure(_error!),
            _ => throw CreateUninitializedException(),
        };
    }

    public TOut Match<TState, TOut>(TState state, Func<TState, T, TOut> onSuccess, Func<TState, TError, TOut> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);

        return _state switch
        {
            SuccessState => onSuccess(state, _value!),
            FailureState => onFailure(state, _error!),
            _ => throw CreateUninitializedException(),
        };
    }

    public void Switch(Action<T> onSuccess, Action<TError> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);

        switch (_state)
        {
            case SuccessState:
                onSuccess(_value!);
                return;
            case FailureState:
                onFailure(_error!);
                return;
            default:
                throw CreateUninitializedException();
        }
    }

    public void Switch<TState>(TState state, Action<TState, T> onSuccess, Action<TState, TError> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);

        switch (_state)
        {
            case SuccessState:
                onSuccess(state, _value!);
                return;
            case FailureState:
                onFailure(state, _error!);
                return;
            default:
                throw CreateUninitializedException();
        }
    }

    public Result<TOut, TError> Map<TOut>(Func<T, TOut> mapper)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        return _state switch
        {
            SuccessState => new Result<TOut, TError>(mapper(_value!)),
            FailureState => new Result<TOut, TError>(_error!),
            _ => throw CreateUninitializedException(),
        };
    }

    public Result<TOut, TError> Map<TState, TOut>(TState state, Func<TState, T, TOut> mapper)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        return _state switch
        {
            SuccessState => new Result<TOut, TError>(mapper(state, _value!)),
            FailureState => new Result<TOut, TError>(_error!),
            _ => throw CreateUninitializedException(),
        };
    }

    public Result<T, TNewError> MapError<TNewError>(Func<TError, TNewError> mapper)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        return _state switch
        {
            SuccessState => new Result<T, TNewError>(_value!),
            FailureState => new Result<T, TNewError>(mapper(_error!)),
            _ => throw CreateUninitializedException(),
        };
    }

    public Result<T, TNewError> MapError<TState, TNewError>(TState state, Func<TState, TError, TNewError> mapper)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        return _state switch
        {
            SuccessState => new Result<T, TNewError>(_value!),
            FailureState => new Result<T, TNewError>(mapper(state, _error!)),
            _ => throw CreateUninitializedException(),
        };
    }

    public Result<TOut, TError> Bind<TOut>(Func<T, Result<TOut, TError>> binder)
    {
        ArgumentNullException.ThrowIfNull(binder);
        return _state switch
        {
            SuccessState => binder(_value!),
            FailureState => new Result<TOut, TError>(_error!),
            _ => throw CreateUninitializedException(),
        };
    }

    public Result<TOut, TError> Bind<TState, TOut>(TState state, Func<TState, T, Result<TOut, TError>> binder)
    {
        ArgumentNullException.ThrowIfNull(binder);
        return _state switch
        {
            SuccessState => binder(state, _value!),
            FailureState => new Result<TOut, TError>(_error!),
            _ => throw CreateUninitializedException(),
        };
    }

    public Result<T, TError> Tap(Action<T> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        switch (_state)
        {
            case SuccessState:
                action(_value!);
                return this;
            case FailureState:
                return this;
            default:
                throw CreateUninitializedException();
        }
    }

    public Result<T, TError> TapError(Action<TError> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        switch (_state)
        {
            case SuccessState:
                return this;
            case FailureState:
                action(_error!);
                return this;
            default:
                throw CreateUninitializedException();
        }
    }

    public Result<T, TError> Ensure(Func<T, bool> predicate, TError error)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        return _state switch
        {
            SuccessState => predicate(_value!) ? this : new Result<T, TError>(error),
            FailureState => this,
            _ => throw CreateUninitializedException(),
        };
    }

    public Result<T, TError> Ensure(Func<T, bool> predicate, Func<T, TError> errorFactory)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        ArgumentNullException.ThrowIfNull(errorFactory);
        return _state switch
        {
            SuccessState => predicate(_value!) ? this : new Result<T, TError>(errorFactory(_value!)),
            FailureState => this,
            _ => throw CreateUninitializedException(),
        };
    }

    public Result<T, TError> Recover(Func<TError, T> fallback)
    {
        ArgumentNullException.ThrowIfNull(fallback);
        return _state switch
        {
            SuccessState => this,
            FailureState => new Result<T, TError>(fallback(_error!)),
            _ => throw CreateUninitializedException(),
        };
    }

    public Result<T, TError> Recover(Func<TError, Result<T, TError>> fallback)
    {
        ArgumentNullException.ThrowIfNull(fallback);
        return _state switch
        {
            SuccessState => this,
            FailureState => fallback(_error!),
            _ => throw CreateUninitializedException(),
        };
    }

    public Result<T, TError> OrElse(Result<T, TError> fallback) => _state switch
    {
        SuccessState => this,
        FailureState => fallback,
        _ => throw CreateUninitializedException(),
    };

    public Result<T, TError> OrElse(Func<TError, Result<T, TError>> fallback) => Recover(fallback);

    public bool Equals(Result<T, TError> other)
    {
        if (_state != other._state)
        {
            return false;
        }

        return _state switch
        {
            SuccessState => EqualityComparer<T>.Default.Equals(_value, other._value),
            FailureState => EqualityComparer<TError>.Default.Equals(_error, other._error),
            _ => true,
        };
    }

    public override bool Equals(object? obj) => obj is Result<T, TError> other && Equals(other);

    public override int GetHashCode() => _state switch
    {
        SuccessState => HashCode.Combine(SuccessState, _value),
        FailureState => HashCode.Combine(FailureState, _error),
        _ => 0,
    };

    public override string ToString() => _state switch
    {
        SuccessState => $"Success({_value})",
        FailureState => $"Failure({_error})",
        _ => "Uninitialized",
    };

    public static bool operator ==(Result<T, TError> left, Result<T, TError> right) => left.Equals(right);

    public static bool operator !=(Result<T, TError> left, Result<T, TError> right) => !left.Equals(right);

    /// <summary>Creates a successful <see cref="Result{T, TError}"/> (always unambiguous, including when <typeparamref name="T"/> equals <typeparamref name="TError"/>).</summary>
    public static Result<T, TError> Ok(T value) => new(value);

    /// <summary>Creates a failed <see cref="Result{T, TError}"/> (always unambiguous, including when <typeparamref name="T"/> equals <typeparamref name="TError"/>).</summary>
    public static Result<T, TError> Fail(TError error) => new(error);

    private InvalidOperationException CreateNotSuccessException() =>
        _state == UninitializedState
            ? CreateUninitializedException()
            : new InvalidOperationException($"Result<{typeof(T).Name}, {typeof(TError).Name}> represents failure: {_error}");

    private InvalidOperationException CreateNotFailureException() =>
        _state == UninitializedState
            ? CreateUninitializedException()
            : new InvalidOperationException($"Result<{typeof(T).Name}, {typeof(TError).Name}> represents success and does not contain an error.");

    private static InvalidOperationException CreateUninitializedException() =>
        new($"Result<{typeof(T).Name}, {typeof(TError).Name}> is uninitialized (default). Use Ok(value) or Fail(error).");
}
