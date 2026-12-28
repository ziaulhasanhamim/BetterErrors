using System.Runtime.CompilerServices;
using BenchmarkDotNet.Attributes;
using BetterErrors;

namespace BetterErrors.Benchmarks;

[MemoryDiagnoser]
public class ResultPatternMatchingBenchmarks
{
    private static readonly Fault SharedFault = Fault.NotFound("Item was not found.");

    private int _value = 42;
    private bool _fail = true;

    [Benchmark(Baseline = true)]
    public int ResultOfInt_Ok_Switch()
    {
        return GetResultOk(_value) switch
        {
            int v => v + 1,
            Fault => -1,
        };
    }

    [Benchmark]
    public int ResultOfInt_Error_Switch()
    {
        return GetResultError(_fail) switch
        {
            int v => v + 1,
            Fault => -1,
        };
    }

    [Benchmark]
    public int ResultOfIntAndEnum_Ok_Switch()
    {
        return GetTypedResultOk(_value) switch
        {
            int v => v + 1,
            MathError => -1,
        };
    }

    [Benchmark]
    public int ResultOfIntAndEnum_Error_Switch()
    {
        return GetTypedResultError(_fail) switch
        {
            int v => v + 1,
            MathError => -1,
        };
    }

    [Benchmark]
    public int BoxedUnion_Ok_Switch()
    {
        return GetBoxedResultOk(_value) switch
        {
            int v => v + 1,
            Fault => -1,
        };
    }

    [Benchmark]
    public int BoxedUnion_Error_Switch()
    {
        return GetBoxedResultError(_fail) switch
        {
            int v => v + 1,
            Fault => -1,
        };
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Result<int> GetResultOk(int value) => value;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Result<int> GetResultError(bool fail) => fail ? SharedFault : 42;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Result<int, MathError> GetTypedResultOk(int value) => value;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Result<int, MathError> GetTypedResultError(bool fail) => fail ? MathError.DivideByZero : 42;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static BoxedResult<int> GetBoxedResultOk(int value) => new(value);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static BoxedResult<int> GetBoxedResultError(bool fail) => fail ? new(SharedFault) : new(42);
}
