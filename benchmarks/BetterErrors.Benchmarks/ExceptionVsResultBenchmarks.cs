using System.Runtime.CompilerServices;
using BenchmarkDotNet.Attributes;
using BetterErrors;

namespace BetterErrors.Benchmarks;

[MemoryDiagnoser]
public class ExceptionVsResultBenchmarks
{
    private static readonly Fault SharedFault = Fault.NotFound("Order was not found.");

    private int _denominator = 0;

    [Benchmark(Baseline = true)]
    public int Result_Failure_CachedFault()
    {
        return DivideWithCachedFault(10, _denominator) switch
        {
            int q => q,
            Fault => -1,
        };
    }

    [Benchmark]
    public int Result_Failure_FreshFault()
    {
        return DivideWithFreshFault(10, _denominator) switch
        {
            int q => q,
            Fault => -1,
        };
    }

    [Benchmark]
    public int Exception_ThrowCatch()
    {
        try
        {
            return DivideThrowing(10, _denominator);
        }
        catch (DivideByZeroException)
        {
            return -1;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Result<int> DivideWithCachedFault(int a, int b) =>
        b == 0 ? SharedFault : a / b;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Result<int> DivideWithFreshFault(int a, int b) =>
        b == 0 ? Fault.Validation("divisor", "Cannot divide by zero.") : a / b;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int DivideThrowing(int a, int b)
    {
        if (b == 0)
        {
            throw new DivideByZeroException("Cannot divide by zero.");
        }

        return a / b;
    }
}
