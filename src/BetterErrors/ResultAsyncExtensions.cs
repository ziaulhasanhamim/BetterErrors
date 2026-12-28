namespace BetterErrors;

/// <summary>
/// Async composition extensions for <see cref="Task{TResult}"/> and <see cref="ValueTask{TResult}"/>
/// wrapping <see cref="Result"/>, <see cref="Result{T}"/>, and <see cref="Result{T, TError}"/>.
/// </summary>
public static class ResultAsyncExtensions
{
    // ==================== Result<T> (sync receiver -> async delegate) ====================

    public static async Task<Result<TOut>> MapAsync<T, TOut>(this Result<T> result, Func<T, Task<TOut>> mapper)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        return result.IsSuccess
            ? new Result<TOut>(await mapper(result.GetValue()).ConfigureAwait(false))
            : new Result<TOut>(result.Error);
    }

    public static async ValueTask<Result<TOut>> MapAsync<T, TOut>(this Result<T> result, Func<T, ValueTask<TOut>> mapper)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        return result.IsSuccess
            ? new Result<TOut>(await mapper(result.GetValue()).ConfigureAwait(false))
            : new Result<TOut>(result.Error);
    }

    public static async Task<Result<TOut>> BindAsync<T, TOut>(this Result<T> result, Func<T, Task<Result<TOut>>> binder)
    {
        ArgumentNullException.ThrowIfNull(binder);
        return result.IsSuccess
            ? await binder(result.GetValue()).ConfigureAwait(false)
            : new Result<TOut>(result.Error);
    }

    public static async ValueTask<Result<TOut>> BindAsync<T, TOut>(this Result<T> result, Func<T, ValueTask<Result<TOut>>> binder)
    {
        ArgumentNullException.ThrowIfNull(binder);
        return result.IsSuccess
            ? await binder(result.GetValue()).ConfigureAwait(false)
            : new Result<TOut>(result.Error);
    }

    public static async Task<Result<T>> EnsureAsync<T>(this Result<T> result, Func<T, Task<bool>> predicate, Fault error)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        ArgumentNullException.ThrowIfNull(error);
        if (!result.IsSuccess)
        {
            return result.IsFailure ? result : throw new InvalidOperationException("Result<T> is uninitialized (default).");
        }

        return await predicate(result.GetValue()).ConfigureAwait(false)
            ? result
            : new Result<T>(error);
    }

    // ==================== Task<Result> ====================

    public static async Task<Result<TOut>> MapAsync<TOut>(this Task<Result> resultTask, Func<TOut> mapper)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(mapper);
        var result = await resultTask.ConfigureAwait(false);
        return result.Map(mapper);
    }

    public static async Task<Result<TOut>> MapAsync<TOut>(this Task<Result> resultTask, Func<Task<TOut>> mapper)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(mapper);
        var result = await resultTask.ConfigureAwait(false);
        return result.IsSuccess
            ? new Result<TOut>(await mapper().ConfigureAwait(false))
            : new Result<TOut>(result.Error);
    }

    public static async Task<Result> BindAsync(this Task<Result> resultTask, Func<Task<Result>> binder)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(binder);
        var result = await resultTask.ConfigureAwait(false);
        return result.IsSuccess
            ? await binder().ConfigureAwait(false)
            : new Result(result.Error);
    }

    public static async Task<Result<TOut>> BindAsync<TOut>(this Task<Result> resultTask, Func<Task<Result<TOut>>> binder)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(binder);
        var result = await resultTask.ConfigureAwait(false);
        return result.IsSuccess
            ? await binder().ConfigureAwait(false)
            : new Result<TOut>(result.Error);
    }

    public static async Task<TOut> MatchAsync<TOut>(
        this Task<Result> resultTask,
        Func<TOut> onSuccess,
        Func<Fault, TOut> onFailure)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        var result = await resultTask.ConfigureAwait(false);
        return result.Match(onSuccess, onFailure);
    }

    public static async Task SwitchAsync(
        this Task<Result> resultTask,
        Action onSuccess,
        Action<Fault> onFailure)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        var result = await resultTask.ConfigureAwait(false);
        result.Switch(onSuccess, onFailure);
    }

    public static async Task<Result> TapAsync(this Task<Result> resultTask, Action onSuccess)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        var result = await resultTask.ConfigureAwait(false);
        return result.Tap(onSuccess);
    }

    public static async Task<Result> TapErrorAsync(this Task<Result> resultTask, Action<Fault> onFailure)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        var result = await resultTask.ConfigureAwait(false);
        return result.TapError(onFailure);
    }

    public static async Task<Result> MapErrorAsync(this Task<Result> resultTask, Func<Fault, Fault> mapper)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        var result = await resultTask.ConfigureAwait(false);
        return result.MapError(mapper);
    }

    // ==================== Task<Result<T>> ====================

    public static async Task<Result<TOut>> MapAsync<T, TOut>(this Task<Result<T>> resultTask, Func<T, TOut> mapper)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        var result = await resultTask.ConfigureAwait(false);
        return result.Map(mapper);
    }

    public static async Task<Result<TOut>> MapAsync<T, TOut>(this Task<Result<T>> resultTask, Func<T, Task<TOut>> mapper)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(mapper);
        var result = await resultTask.ConfigureAwait(false);
        return result.IsSuccess
            ? new Result<TOut>(await mapper(result.GetValue()).ConfigureAwait(false))
            : new Result<TOut>(result.Error);
    }

    public static async Task<Result<TOut>> BindAsync<T, TOut>(this Task<Result<T>> resultTask, Func<T, Result<TOut>> binder)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        var result = await resultTask.ConfigureAwait(false);
        return result.Bind(binder);
    }

    public static async Task<Result<TOut>> BindAsync<T, TOut>(this Task<Result<T>> resultTask, Func<T, Task<Result<TOut>>> binder)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(binder);
        var result = await resultTask.ConfigureAwait(false);
        return result.IsSuccess
            ? await binder(result.GetValue()).ConfigureAwait(false)
            : new Result<TOut>(result.Error);
    }

    public static async Task<Result> BindAsync<T>(this Task<Result<T>> resultTask, Func<T, Task<Result>> binder)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(binder);
        var result = await resultTask.ConfigureAwait(false);
        return result.IsSuccess
            ? await binder(result.GetValue()).ConfigureAwait(false)
            : new Result(result.Error);
    }

    public static async Task<TOut> MatchAsync<T, TOut>(
        this Task<Result<T>> resultTask,
        Func<T, TOut> onSuccess,
        Func<Fault, TOut> onFailure)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        var result = await resultTask.ConfigureAwait(false);
        return result.Match(onSuccess, onFailure);
    }

    public static async Task<TOut> MatchAsync<T, TOut>(
        this Task<Result<T>> resultTask,
        Func<T, Task<TOut>> onSuccess,
        Func<Fault, Task<TOut>> onFailure)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        var result = await resultTask.ConfigureAwait(false);
        return result.IsSuccess
            ? await onSuccess(result.GetValue()).ConfigureAwait(false)
            : await onFailure(result.Error).ConfigureAwait(false);
    }

    public static async Task SwitchAsync<T>(
        this Task<Result<T>> resultTask,
        Action<T> onSuccess,
        Action<Fault> onFailure)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        var result = await resultTask.ConfigureAwait(false);
        result.Switch(onSuccess, onFailure);
    }

    public static async Task<Result<T>> TapAsync<T>(this Task<Result<T>> resultTask, Action<T> action)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        var result = await resultTask.ConfigureAwait(false);
        return result.Tap(action);
    }

    public static async Task<Result<T>> TapAsync<T>(this Task<Result<T>> resultTask, Func<T, Task> action)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(action);
        var result = await resultTask.ConfigureAwait(false);
        if (result.IsSuccess)
        {
            await action(result.GetValue()).ConfigureAwait(false);
            return result;
        }

        _ = result.Error; // Throws InvalidOperationException if uninitialized
        return result;
    }

    public static async Task<Result<T>> TapErrorAsync<T>(this Task<Result<T>> resultTask, Action<Fault> action)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        var result = await resultTask.ConfigureAwait(false);
        return result.TapError(action);
    }

    public static async Task<Result<T>> EnsureAsync<T>(this Task<Result<T>> resultTask, Func<T, bool> predicate, Fault error)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        var result = await resultTask.ConfigureAwait(false);
        return result.Ensure(predicate, error);
    }

    public static async Task<Result<T>> EnsureAsync<T>(this Task<Result<T>> resultTask, Func<T, Task<bool>> predicate, Fault error)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        var result = await resultTask.ConfigureAwait(false);
        return await result.EnsureAsync(predicate, error).ConfigureAwait(false);
    }

    public static async Task<Result<T>> MapErrorAsync<T>(this Task<Result<T>> resultTask, Func<Fault, Fault> mapper)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        var result = await resultTask.ConfigureAwait(false);
        return result.MapError(mapper);
    }

    public static async Task<Result<T>> RecoverAsync<T>(this Task<Result<T>> resultTask, Func<Fault, T> fallback)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        var result = await resultTask.ConfigureAwait(false);
        return result.Recover(fallback);
    }

    public static async Task<Result<T>> RecoverAsync<T>(this Task<Result<T>> resultTask, Func<Fault, Task<Result<T>>> fallback)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(fallback);
        var result = await resultTask.ConfigureAwait(false);
        if (result.IsSuccess)
        {
            return result;
        }

        return await fallback(result.Error).ConfigureAwait(false);
    }

    public static async Task<Result<T>> OrElseAsync<T>(this Task<Result<T>> resultTask, Func<Fault, Task<Result<T>>> fallback) =>
        await resultTask.RecoverAsync(fallback).ConfigureAwait(false);

    // ==================== ValueTask<Result<T>> ====================

    public static async ValueTask<Result<TOut>> MapAsync<T, TOut>(this ValueTask<Result<T>> resultTask, Func<T, TOut> mapper)
    {
        var result = await resultTask.ConfigureAwait(false);
        return result.Map(mapper);
    }

    public static async ValueTask<Result<TOut>> MapAsync<T, TOut>(this ValueTask<Result<T>> resultTask, Func<T, ValueTask<TOut>> mapper)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        var result = await resultTask.ConfigureAwait(false);
        return result.IsSuccess
            ? new Result<TOut>(await mapper(result.GetValue()).ConfigureAwait(false))
            : new Result<TOut>(result.Error);
    }

    public static async ValueTask<Result<TOut>> BindAsync<T, TOut>(this ValueTask<Result<T>> resultTask, Func<T, ValueTask<Result<TOut>>> binder)
    {
        ArgumentNullException.ThrowIfNull(binder);
        var result = await resultTask.ConfigureAwait(false);
        return result.IsSuccess
            ? await binder(result.GetValue()).ConfigureAwait(false)
            : new Result<TOut>(result.Error);
    }

    public static async ValueTask<TOut> MatchAsync<T, TOut>(
        this ValueTask<Result<T>> resultTask,
        Func<T, TOut> onSuccess,
        Func<Fault, TOut> onFailure)
    {
        var result = await resultTask.ConfigureAwait(false);
        return result.Match(onSuccess, onFailure);
    }

    public static async ValueTask<Result<T>> RecoverAsync<T>(
        this ValueTask<Result<T>> resultTask,
        Func<Fault, ValueTask<Result<T>>> fallback)
    {
        ArgumentNullException.ThrowIfNull(fallback);
        var result = await resultTask.ConfigureAwait(false);
        if (result.IsSuccess)
        {
            return result;
        }

        return await fallback(result.Error).ConfigureAwait(false);
    }

    // ==================== Task<Result<T, TError>> ====================

    public static async Task<Result<TOut, TError>> MapAsync<T, TError, TOut>(
        this Task<Result<T, TError>> resultTask,
        Func<T, TOut> mapper)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        var result = await resultTask.ConfigureAwait(false);
        return result.Map(mapper);
    }

    public static async Task<Result<TOut, TError>> MapAsync<T, TError, TOut>(
        this Task<Result<T, TError>> resultTask,
        Func<T, Task<TOut>> mapper)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(mapper);
        var result = await resultTask.ConfigureAwait(false);
        return result.IsSuccess
            ? new Result<TOut, TError>(await mapper(result.GetValue()).ConfigureAwait(false))
            : new Result<TOut, TError>(result.Error);
    }

    public static async Task<Result<TOut, TError>> BindAsync<T, TError, TOut>(
        this Task<Result<T, TError>> resultTask,
        Func<T, Task<Result<TOut, TError>>> binder)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(binder);
        var result = await resultTask.ConfigureAwait(false);
        return result.IsSuccess
            ? await binder(result.GetValue()).ConfigureAwait(false)
            : new Result<TOut, TError>(result.Error);
    }

    public static async Task<TOut> MatchAsync<T, TError, TOut>(
        this Task<Result<T, TError>> resultTask,
        Func<T, TOut> onSuccess,
        Func<TError, TOut> onFailure)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        var result = await resultTask.ConfigureAwait(false);
        return result.Match(onSuccess, onFailure);
    }

    public static async Task<Result<T, TNewError>> MapErrorAsync<T, TError, TNewError>(
        this Task<Result<T, TError>> resultTask,
        Func<TError, TNewError> mapper)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        var result = await resultTask.ConfigureAwait(false);
        return result.MapError(mapper);
    }
}
