# BetterErrors

Zero-boxing C# 15 discriminated union `Result` and structured `Fault` types for .NET 11.

```bash
dotnet add package BetterErrors
```

## What Changed in v2.0

- **C# 15 native `[Union]` structs with zero boxing** — `Result`, `Result<T>`, and `Result<T, TError>` implement `[Union]` / `IUnion` with `HasValue` + `TryGetValue(out ...)` so pattern matching and `switch` expressions never box value types.
- **Compact memory layout** — `Result` is **8 bytes**, `Result<long>` / `Result<string>` are **16 bytes**, and `Result<Guid>` / `Result<decimal>` are **24 bytes** using a single internal `SuccessSentinel` reference.
- **No `IError` interface** — `Fault` is an abstract record base type, so every built-in and custom error converts implicitly into `Result` and `Result<T>`.
- **Safe `default`** — `default(Result)` and `default(Result<T>)` report `IsUninitialized == true`, `HasValue == false`, `IsSuccess == false`, and `IsFailure == false`.
- **Zero dependencies & AOT compatible** — `IsAotCompatible=true`, no `Nopen.NET`.
- **Fixed `AggregateError.Message`** — always returns a formatted summary instead of throwing `InvalidOperationException`.

## Quick Start

```csharp
using BetterErrors;

Result<User> GetUser(Guid id)
{
    if (id == Guid.Empty)
        return Fault.Validation("id", "User ID is required.");

    var user = FindUser(id);
    return user is null
        ? Fault.NotFoundFor("User", id)
        : user;
}

// Exhaustive C# 15 union switch (zero boxing)
var message = GetUser(userId) switch
{
    User user => $"Hello, {user.Name}",
    NotFoundError nf => $"404: {nf.Message}",
    ValidationError ve => $"400: {ve.Errors.Length} field error(s)",
    Fault fault => $"[{fault.Code}] {fault.Message}",
};
```

> **Note on `Result<T>.Value`:** C# 15 `[Union]` requires a public `object? Value { get; }` property (`CS9386`). It is hidden from IntelliSense via `[EditorBrowsable(EditorBrowsableState.Never)]`. Use `GetValue()`, `TryGetValue(out T value)`, `ValueOr(fallback)`, `Deconstruct`, or pattern matching instead.

## Typed Errors with `Result<T, TError>`

Use `Result<T, TError>` when a function has a closed error type (including value types like `enum` or `readonly struct`):

```csharp
public enum MathError : byte { DivideByZero, Overflow }

static Result<int, MathError> Divide(int a, int b)
{
    if (b == 0) return MathError.DivideByZero;
    if (a == int.MinValue && b == -1) return MathError.Overflow;
    return a / b;
}

var text = Divide(10, 0) switch
{
    int q => q.ToString(),
    MathError.DivideByZero => "Cannot divide by zero",
    MathError.Overflow => "Overflow",
    MathError other => $"Math error: {other}",
};
```

When `T` and `TError` are the same type (for example `Result<string, string>`), use `Ok(...)`, `Fail(...)`, and `TryGetError(out var error)` to avoid overload ambiguity.

## Chaining & Async Composition

```csharp
var port = ParsePort("70000")
    .Ensure(p => p is >= 1 and <= 65535, Fault.Validation("port", "Out of range."))
    .Map(p => new Uri($"http://localhost:{p}"))
    .Recover(_ => new Uri("http://localhost:8080"));

var saved = await LoadUserAsync(id)
    .BindAsync(user => SaveAuditAsync(user))
    .MatchAsync(
        () => "Saved",
        fault => $"Failed ({fault.ToHttpStatusCode()}): {fault.Message}");
```

Stateless `TState` overloads are provided for `Match`, `Switch`, `Map`, `MapError`, `Bind`, `Tap`, `TapError`, `Ensure`, and `ValueOr` to avoid closure allocations on hot paths.

## Built-in Fault Types

All built-in errors are `sealed record` types inheriting from `Fault`:

| Type | Category | HTTP | Retryable |
| --- | --- | --- | --- |
| `Error` | `General` | 400 | No |
| `ValidationError` | `Validation` | 400 | No |
| `UnauthorizedError` | `Unauthorized` | 401 | No |
| `ForbiddenError` | `Forbidden` | 403 | No |
| `NotFoundError` | `NotFound` | 404 | No |
| `TimeoutError` | `Timeout` | 408 | Yes |
| `ConflictError` | `Conflict` | 409 | No |
| `PreconditionError` | `Precondition` | 412 | No |
| `UnprocessableError` | `Unprocessable` | 422 | No |
| `RateLimitError` | `RateLimited` | 429 | Yes |
| `CancelledError` | `Cancelled` | 499 | No |
| `DependencyError` | `Dependency` | 502 | Yes |
| `UnavailableError` | `Unavailable` | 503 | Yes |
| `UnexpectedError` | `Unexpected` | 500 | No |
| `AggregateError` | `Aggregate` | 400 | If all are |

Every `Fault` supports:
- `ErrorCode` (ordinal equality, dot-delimited `CategoryPrefix`, implicit `string` conversion)
- `Cause` chain inspection: `fault.Is<T>()`, `fault.As<T>()`, `fault.HasCode(code)`, `fault.ContainsCode(code)`
- `Help` remediation hints, `Metadata` (null by default), opt-in `WithSource()` caller info
- `ToHttpStatusCode()` and `ToGrpcStatusCode()` mappings

## Custom Faults

```csharp
public sealed record ConfigNotFoundError(string Path)
    : Fault($"Configuration file '{Path}' was not found.", ErrorCode.From("Config.NotFound"))
{
    public override ErrorCategory Category => ErrorCategory.NotFound;
}
```

## Roslyn Analyzers

`BetterErrors.Analyzers` ships three compile-time checks (zero runtime overhead):

| Rule | Severity | What it catches |
| --- | --- | --- |
| `BE0001` | Warning | Ignoring a `Result`, `Result<T>`, or `Result<T, TError>` return value |
| `BE0003` | Warning | Using uninitialized `default(Result)` / `default` literal (exempts `out` assignments) |
| `BE0007` | Warning | Reading `.Value` directly (boxes via `IUnion.Value`; prefer `GetValue()`, `TryGetValue`, or pattern matching) |

## Benchmarks

Measured with BenchmarkDotNet `0.16.0-preview.2` (`ShortRun`) on macOS Sequoia 15.7.4, Apple M1, `.NET 11.0.0` (Arm64 RyuJIT). Full tables and reproduction commands live in [`benchmarks/README.md`](benchmarks/README.md).

| Scenario | Mean | Allocated |
| --- | ---: | ---: |
| `Result<int, MathError>` ok `switch` | 1.498 ns | 0 B |
| `Result<int>` ok `switch` (custom `[Union]`) | 1.672 ns | 0 B |
| C# 15 shorthand `union` ok `switch` | 7.064 ns | 24 B |
| `Result<int>` failure (cached `Fault`) | 2.035 ns | 0 B |
| `Exception` throw + catch | 1,025.230 ns | 296 B |
| `Match` ok (`TState` stateless, no-inline) | 3.245 ns | 0 B |
| `Match` ok (capturing lambda, no-inline) | 24.376 ns | 112 B |
| `ValueTask<Result<int>>` await (sync complete) | 12.69 ns | 0 B |
| `Task<Result<int>>` await (sync complete) | 27.39 ns | 152 B |

## License

MIT
