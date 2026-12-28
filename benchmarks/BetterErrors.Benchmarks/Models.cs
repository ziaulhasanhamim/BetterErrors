using BetterErrors;

namespace BetterErrors.Benchmarks;

/// <summary>
/// Compact 1-byte typed error enum for benchmarking <see cref="Result{T, TError}"/>.
/// </summary>
public enum MathError : byte
{
    DivideByZero = 1,
    Overflow = 2,
}

/// <summary>
/// C# 15 shorthand union declaration. Its default generated storage uses <c>object?</c>,
/// so value types like <see cref="int"/> are boxed on construction.
/// </summary>
public union BoxedResult<T>(T, Fault);
