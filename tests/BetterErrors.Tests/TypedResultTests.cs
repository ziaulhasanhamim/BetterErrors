namespace BetterErrors.Tests;

public sealed class TypedResultTests
{
    public enum MathError : byte
    {
        None = 0,
        DivideByZero = 1,
        Overflow = 2,
    }

    public readonly record struct ApiError(int Status, string Code);

    public sealed record RefError(string Reason);

    [Fact]
    public void EnumError_SuccessAndFailure()
    {
        Result<int, MathError> ok = 42;
        Assert.True(ok.IsSuccess);
        Assert.False(ok.IsFailure);
        Assert.False(ok.IsUninitialized);
        Assert.True(ok.HasValue);
        Assert.Equal(42, ok.GetValue());
        Assert.Throws<InvalidOperationException>(() => _ = ok.Error);
        Assert.Throws<InvalidOperationException>(() => _ = ok.GetError());

        Result<int, MathError> fail = MathError.DivideByZero;
        Assert.True(fail.IsFailure);
        Assert.False(fail.IsSuccess);
        Assert.Equal(MathError.DivideByZero, fail.Error);
        Assert.Equal(MathError.DivideByZero, fail.GetError());
        Assert.Throws<InvalidOperationException>(() => _ = fail.GetValue());
    }

    [Fact]
    public void StructAndReferenceErrors_WorkCorrectly()
    {
        var apiErr = new ApiError(404, "missing");
        Result<string, ApiError> structFail = apiErr;
        Assert.True(structFail.IsFailure);
        Assert.Equal(apiErr, structFail.Error);

        var refErr = new RefError("denied");
        Result<int, RefError> refFail = refErr;
        Assert.True(refFail.IsFailure);
        Assert.Same(refErr, refFail.Error);
    }

    [Fact]
    public void SameValueAndErrorTypes_AreUnambiguousWithFactories()
    {
        var okStr = Result<string, string>.Ok("good");
        var failStr = Result<string, string>.Fail("bad");

        Assert.True(okStr.IsSuccess);
        Assert.False(okStr.IsFailure);
        Assert.Equal("good", okStr.GetValue());
        Assert.False(okStr.TryGetError(out _));

        Assert.True(failStr.IsFailure);
        Assert.False(failStr.IsSuccess);
        Assert.Equal("bad", failStr.Error);
        Assert.True(failStr.TryGetError(out var strErr));
        Assert.Equal("bad", strErr);

        var okInt = Result<int, int>.Ok(1);
        var failInt = Result<int, int>.Fail(2);
        Assert.True(okInt.IsSuccess);
        Assert.Equal(1, okInt.GetValue());
        Assert.True(failInt.IsFailure);
        Assert.Equal(2, failInt.GetError());
        Assert.False(okInt.Equals(failInt));

        var okViaResult = Result.Ok<string, string>("good");
        var failViaResult = Result.Fail<string, string>("bad");
        Assert.Equal(okStr, okViaResult);
        Assert.Equal(failStr, failViaResult);
    }

    [Fact]
    public void Default_IsUninitializedAndSafe()
    {
        Result<int, MathError> r = default;

        Assert.False(r.HasValue);
        Assert.False(r.IsSuccess);
        Assert.False(r.IsFailure);
        Assert.True(r.IsUninitialized);
        Assert.Equal(99, r.ValueOr(99));
        Assert.Equal(0, r.ValueOrDefault());
        Assert.False(r.TryGetValue(out int val));
        Assert.Equal(0, val);
        Assert.False(r.TryGetValue(out MathError err));
        Assert.Equal(default, err);
        Assert.False(r.TryGetError(out MathError err2));
        Assert.Equal(default, err2);
        Assert.Equal("Uninitialized", r.ToString());

        Assert.Throws<InvalidOperationException>(() => r.GetValue());
        Assert.Throws<InvalidOperationException>(() => r.GetError());
        Assert.Throws<InvalidOperationException>(() => _ = r.Error);
        Assert.Throws<InvalidOperationException>(() => r.ValueOr(_ => 1));
        Assert.Throws<InvalidOperationException>(() => r.ValueOr(1, static (s, _) => s));
        Assert.Throws<InvalidOperationException>(() => r.Deconstruct(out _, out _, out _));
        Assert.Throws<InvalidOperationException>(() => r.Match(v => v, _ => -1));
        Assert.Throws<InvalidOperationException>(() => r.Match(1, static (s, v) => s + v, static (s, _) => s));
        Assert.Throws<InvalidOperationException>(() => r.Switch(_ => { }, _ => { }));
        Assert.Throws<InvalidOperationException>(() => r.Switch(1, static (_, _) => { }, static (_, _) => { }));
        Assert.Throws<InvalidOperationException>(() => r.Map(v => v + 1));
        Assert.Throws<InvalidOperationException>(() => r.Map(1, static (s, v) => s + v));
        Assert.Throws<InvalidOperationException>(() => r.MapError(e => e.ToString()));
        Assert.Throws<InvalidOperationException>(() => r.MapError(1, static (s, e) => $"{s}:{e}"));
        Assert.Throws<InvalidOperationException>(() => r.Bind(v => Result<int, MathError>.Ok(v)));
        Assert.Throws<InvalidOperationException>(() => r.Bind(1, static (s, v) => Result<int, MathError>.Ok(s + v)));
        Assert.Throws<InvalidOperationException>(() => r.Tap(_ => { }));
        Assert.Throws<InvalidOperationException>(() => r.TapError(_ => { }));
        Assert.Throws<InvalidOperationException>(() => r.Ensure(v => v > 0, MathError.Overflow));
        Assert.Throws<InvalidOperationException>(() => r.Ensure(v => v > 0, _ => MathError.Overflow));
        Assert.Throws<InvalidOperationException>(() => r.Recover(_ => 1));
        Assert.Throws<InvalidOperationException>(() => r.Recover(_ => Result<int, MathError>.Ok(1)));
        Assert.Throws<InvalidOperationException>(() => r.OrElse(Result<int, MathError>.Ok(1)));
        Assert.Throws<InvalidOperationException>(() => r.OrElse(_ => Result<int, MathError>.Ok(1)));
    }

    [Fact]
    public void AllCombinators_WorkAcrossSuccessAndFailure()
    {
        Result<int, MathError> ok = 10;
        Result<int, MathError> fail = MathError.Overflow;

        Assert.Equal(10, ok.ValueOr(99));
        Assert.Equal(99, fail.ValueOr(99));
        Assert.Equal(10, ok.ValueOr(_ => 50));
        Assert.Equal((int)MathError.Overflow, fail.ValueOr(e => (int)e));
        Assert.Equal(10, ok.ValueOr(100, static (s, _) => s));
        Assert.Equal(102, fail.ValueOr(100, static (s, e) => s + (int)e));

        var (isOk1, v1, e1) = ok;
        Assert.True(isOk1);
        Assert.Equal(10, v1);
        Assert.Equal(default, e1);

        var (isOk2, v2, e2) = fail;
        Assert.False(isOk2);
        Assert.Equal(0, v2);
        Assert.Equal(MathError.Overflow, e2);

        Assert.Equal(20, ok.Map(v => v * 2).GetValue());
        Assert.Equal(30, ok.Map(3, static (s, v) => s * v).GetValue());
        Assert.Equal(MathError.Overflow, fail.Map(v => v * 2).Error);
        Assert.Equal(MathError.Overflow, fail.Map(3, static (s, v) => s * v).Error);

        Assert.Equal(10, ok.MapError(e => e.ToString()).GetValue());
        Assert.Equal("Overflow", fail.MapError(e => e.ToString()).Error);
        Assert.Equal("err:Overflow", fail.MapError("err", static (s, e) => $"{s}:{e}").Error);

        Assert.Equal("10", ok.Bind(v => Result<string, MathError>.Ok(v.ToString())).GetValue());
        Assert.Equal("15", ok.Bind(5, static (s, v) => Result<string, MathError>.Ok((s + v).ToString())).GetValue());
        Assert.Equal(MathError.Overflow, fail.Bind(v => Result<string, MathError>.Ok(v.ToString())).Error);
        Assert.Equal(MathError.Overflow, fail.Bind(5, static (s, v) => Result<string, MathError>.Ok((s + v).ToString())).Error);

        Assert.Equal("v:10", ok.Match(v => $"v:{v}", e => $"e:{e}"));
        Assert.Equal("e:Overflow", fail.Match(v => $"v:{v}", e => $"e:{e}"));
        Assert.Equal(15, ok.Match(5, static (s, v) => s + v, static (s, _) => -s));
        Assert.Equal(-5, fail.Match(5, static (s, v) => s + v, static (s, _) => -s));

        var log = new List<string>();
        ok.Switch(v => log.Add($"ok:{v}"), e => log.Add($"err:{e}"));
        fail.Switch(v => log.Add($"ok:{v}"), e => log.Add($"err:{e}"));
        ok.Switch(log, static (l, v) => l.Add($"sok:{v}"), static (l, e) => l.Add($"serr:{e}"));
        fail.Switch(log, static (l, v) => l.Add($"sok:{v}"), static (l, e) => l.Add($"serr:{e}"));
        ok.Tap(v => log.Add($"tap:{v}")).TapError(e => log.Add($"te:{e}"));
        fail.Tap(v => log.Add($"tap:{v}")).TapError(e => log.Add($"te:{e}"));
        Assert.Equal(["ok:10", "err:Overflow", "sok:10", "serr:Overflow", "tap:10", "te:Overflow"], log);

        Assert.Equal(ok, ok.Ensure(v => v > 0, MathError.DivideByZero));
        Assert.Equal(MathError.DivideByZero, ok.Ensure(v => v < 0, MathError.DivideByZero).Error);
        Assert.Equal(MathError.Overflow, ok.Ensure(v => v < 0, _ => MathError.Overflow).Error);
        Assert.Equal(MathError.Overflow, fail.Ensure(_ => false, MathError.DivideByZero).Error);

        Assert.Equal(10, ok.Recover(_ => 99).GetValue());
        Assert.Equal(99, fail.Recover(_ => 99).GetValue());
        Assert.Equal(99, fail.Recover(_ => Result<int, MathError>.Ok(99)).GetValue());
        Assert.Equal(99, fail.OrElse(Result<int, MathError>.Ok(99)).GetValue());
        Assert.Equal(99, fail.OrElse(_ => Result<int, MathError>.Ok(99)).GetValue());
    }

    [Fact]
    public void UnionSwitchPatternMatching_CoversAllStates()
    {
        static int Eval(Result<int, MathError> r) => r switch
        {
            int x => x,
            MathError.DivideByZero => -1,
            MathError => -2,
            null => -3,
        };

        Assert.Equal(42, Eval(42));
        Assert.Equal(-1, Eval(MathError.DivideByZero));
        Assert.Equal(-2, Eval(MathError.Overflow));
        Assert.Equal(-3, Eval(default));
    }

    [Fact]
    public void Equality_HashCode_And_ToString()
    {
        Result<int, MathError> u1 = default;
        Result<int, MathError> u2 = default;
        Result<int, MathError> ok1 = 5;
        Result<int, MathError> ok2 = 5;
        Result<int, MathError> f1 = MathError.DivideByZero;
        Result<int, MathError> f2 = MathError.DivideByZero;
        Result<int, MathError> f3 = MathError.Overflow;

        Assert.True(u1 == u2);
        Assert.True(ok1 == ok2);
        Assert.True(f1 == f2);
        Assert.True(f1 != f3);
        Assert.True(ok1 != f1);
        Assert.True(ok1 != u1);
        Assert.Equal(ok1.GetHashCode(), ok2.GetHashCode());
        Assert.Equal(f1.GetHashCode(), f2.GetHashCode());
        Assert.Equal(0, u1.GetHashCode());
        Assert.Equal("Success(5)", ok1.ToString());
        Assert.Equal("Failure(DivideByZero)", f1.ToString());
        Assert.True(ok1.Equals((object)ok2));
        Assert.False(ok1.Equals("x"));
    }
}
