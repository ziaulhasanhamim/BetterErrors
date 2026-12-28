using System.Runtime.CompilerServices;

namespace BetterErrors.Tests;

public sealed class ZeroAllocationTests
{
    public enum MathError : byte
    {
        None = 0,
        DivideByZero = 1,
        Overflow = 2,
    }

    [Fact]
    public void StructSizes_MatchCompactLayoutExpectations()
    {
        Assert.True(Unsafe.SizeOf<Result>() <= 8, $"Expected Result <= 8 bytes, got {Unsafe.SizeOf<Result>()}");
        Assert.True(Unsafe.SizeOf<Result<int>>() <= 16, $"Expected Result<int> <= 16 bytes, got {Unsafe.SizeOf<Result<int>>()}");
        Assert.True(Unsafe.SizeOf<Result<long>>() <= 16, $"Expected Result<long> <= 16 bytes, got {Unsafe.SizeOf<Result<long>>()}");
        Assert.True(Unsafe.SizeOf<Result<string>>() <= 16, $"Expected Result<string> <= 16 bytes, got {Unsafe.SizeOf<Result<string>>()}");
        Assert.True(Unsafe.SizeOf<Result<int, MathError>>() <= 12, $"Expected Result<int, MathError> <= 12 bytes, got {Unsafe.SizeOf<Result<int, MathError>>()}");
    }

    [Fact]
    public void SwitchPatternMatching_OnResultOfInt_AllocatesZeroBytes()
    {
        Result<int> ok = 42;
        Result<int> fail = Result.Fail<int>(new Error("boom"));

        var sink = 0;
        for (var i = 0; i < 100; i++)
        {
            sink += SwitchResultInt(ok) + SwitchResultInt(fail);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++)
        {
            sink += SwitchResultInt(ok) + SwitchResultInt(fail);
        }
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, allocated);
        Assert.True(sink != 0);
    }

    [Fact]
    public void SwitchPatternMatching_OnTypedResult_AllocatesZeroBytes()
    {
        Result<int, MathError> ok = 7;
        Result<int, MathError> fail = MathError.DivideByZero;

        var sink = 0;
        for (var i = 0; i < 100; i++)
        {
            sink += SwitchTyped(ok) + SwitchTyped(fail);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++)
        {
            sink += SwitchTyped(ok) + SwitchTyped(fail);
        }
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, allocated);
        Assert.True(sink != 0);
    }

    [Fact]
    public void TryGetValue_And_TryGetError_AllocateZeroBytes()
    {
        Result<int> ok = 123;
        Result<int> fail = Result.Fail<int>(new Error("err"));

        var sink = 0;
        for (var i = 0; i < 100; i++)
        {
            sink += ProbeTryGet(ok) + ProbeTryGet(fail);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++)
        {
            sink += ProbeTryGet(ok) + ProbeTryGet(fail);
        }
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, allocated);
        Assert.True(sink != 0);
    }

    [Fact]
    public void StatelessTState_Match_Map_Bind_AllocateZeroBytes()
    {
        Result<int> ok = 10;
        Result<int> fail = Result.Fail<int>(new Error("err"));

        var sink = 0;
        for (var i = 0; i < 100; i++)
        {
            sink += RunStatelessPipeline(ok, 3) + RunStatelessPipeline(fail, 3);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++)
        {
            sink += RunStatelessPipeline(ok, 3) + RunStatelessPipeline(fail, 3);
        }
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, allocated);
        Assert.True(sink != 0);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int SwitchResultInt(Result<int> r) => r switch
    {
        int x => x,
        Fault => -1,
        null => -2,
    };

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int SwitchTyped(Result<int, MathError> r) => r switch
    {
        int x => x,
        MathError.DivideByZero => -1,
        MathError => -2,
        null => -3,
    };

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int ProbeTryGet(Result<int> r)
    {
        if (r.TryGetValue(out int value))
        {
            return value;
        }

        return r.TryGetError(out _) ? -1 : -2;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int RunStatelessPipeline(Result<int> r, int multiplier) =>
        r.Map(multiplier, static (m, v) => v * m)
         .Bind(1, static (add, v) => Result.Ok(v + add))
         .Match(2, static (sub, v) => v - sub, static (sub, _) => -sub);
}
