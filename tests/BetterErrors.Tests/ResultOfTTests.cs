namespace BetterErrors.Tests;

public sealed class ResultOfTTests
{
    private readonly record struct Point(int X, int Y);
    private sealed record User(string Name);

    [Fact]
    public void ValueTypes_WorkCorrectly()
    {
        Result<int> rInt = 42;
        Assert.True(rInt.IsSuccess);
        Assert.False(rInt.IsFailure);
        Assert.False(rInt.IsUninitialized);
        Assert.True(rInt.HasValue);
        Assert.Equal(42, rInt.GetValue());
        Assert.Equal(42, rInt.ValueOr(0));
        Assert.Equal(42, rInt.ValueOrDefault());
        Assert.Throws<InvalidOperationException>(() => _ = rInt.Error);

        Result<long> rLong = 9_876_543_210L;
        Assert.Equal(9_876_543_210L, rLong.GetValue());

        var id = Guid.NewGuid();
        Result<Guid> rGuid = id;
        Assert.Equal(id, rGuid.GetValue());

        var pt = new Point(3, 4);
        Result<Point> rPoint = pt;
        Assert.Equal(pt, rPoint.GetValue());
    }

    [Fact]
    public void ReferenceTypes_And_NullableValue_WorkCorrectly()
    {
        Result<string> rStr = "hello";
        Assert.True(rStr.IsSuccess);
        Assert.Equal("hello", rStr.GetValue());

        var user = new User("Alice");
        Result<User> rUser = user;
        Assert.Equal(user, rUser.GetValue());

        Result<string?> rNull = Result<string?>.Ok(null);
        Assert.True(rNull.IsSuccess);
        Assert.True(rNull.HasValue);
        Assert.False(rNull.IsUninitialized);
        Assert.Null(rNull.GetValue());
        Assert.True(rNull.TryGetValue(out string? extracted));
        Assert.Null(extracted);
        Assert.False(rNull.TryGetError(out _));
        Assert.Equal("Success()", rNull.ToString());
    }

    [Fact]
    public void ResultOfFault_ExplicitFactoriesAreUnambiguous()
    {
        var payload = new Error("payload-value");
        var failure = new NotFoundError("actual-failure");

        var ok = Result<Fault>.Ok(payload);
        Assert.True(ok.IsSuccess);
        Assert.Same(payload, ok.GetValue());
        Assert.False(ok.TryGetError(out _));

        var fail = Result<Fault>.Fail(failure);
        Assert.True(fail.IsFailure);
        Assert.Same(failure, fail.Error);
        Assert.True(fail.TryGetError(out var err));
        Assert.Same(failure, err);
    }

    [Fact]
    public void Default_IsUninitializedAndSafe()
    {
        Result<int> r = default;

        Assert.False(r.HasValue);
        Assert.False(r.IsSuccess);
        Assert.False(r.IsFailure);
        Assert.True(r.IsUninitialized);
        Assert.Equal(99, r.ValueOr(99));
        Assert.Equal(0, r.ValueOrDefault());
        Assert.False(r.TryGetValue(out int val));
        Assert.Equal(0, val);
        Assert.False(r.TryGetValue(out Fault? err));
        Assert.Null(err);
        Assert.False(r.TryGetError(out Fault? err2));
        Assert.Null(err2);
        Assert.Equal("Uninitialized", r.ToString());

        Assert.Throws<InvalidOperationException>(() => r.GetValue());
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
        Assert.Throws<InvalidOperationException>(() => r.MapError(f => f));
        Assert.Throws<InvalidOperationException>(() => r.MapError(1, static (_, f) => f));
        Assert.Throws<InvalidOperationException>(() => r.Bind(v => Result.Ok(v)));
        Assert.Throws<InvalidOperationException>(() => r.Bind(1, static (s, v) => Result.Ok(s + v)));
        Assert.Throws<InvalidOperationException>(() => r.Bind(_ => Result.Ok()));
        Assert.Throws<InvalidOperationException>(() => r.Tap(_ => { }));
        Assert.Throws<InvalidOperationException>(() => r.Tap(1, static (_, _) => { }));
        Assert.Throws<InvalidOperationException>(() => r.TapError(_ => { }));
        Assert.Throws<InvalidOperationException>(() => r.TapError(1, static (_, _) => { }));
        Assert.Throws<InvalidOperationException>(() => r.Ensure(v => v > 0, new Error("e")));
        Assert.Throws<InvalidOperationException>(() => r.Ensure(v => v > 0, _ => new Error("e")));
        Assert.Throws<InvalidOperationException>(() => r.Ensure(0, static (s, v) => v > s, static (_, _) => new Error("e")));
        Assert.Throws<InvalidOperationException>(() => r.Recover(_ => 1));
        Assert.Throws<InvalidOperationException>(() => r.Recover(_ => Result.Ok(1)));
        Assert.Throws<InvalidOperationException>(() => r.OrElse(Result.Ok(1)));
        Assert.Throws<InvalidOperationException>(() => r.OrElse(_ => Result.Ok(1)));
        Assert.Throws<InvalidOperationException>(() => r.ToResult());
        Assert.Throws<InvalidOperationException>(() => r.ToTyped(f => f.Message));
    }

    [Fact]
    public void TryGetValue_TryGetError_And_Deconstruct()
    {
        var ok = Result.Ok("abc");
        Assert.True(ok.TryGetValue(out string? okVal));
        Assert.Equal("abc", okVal);
        Assert.False(ok.TryGetValue(out Fault? okErr));
        Assert.Null(okErr);

        var (isOk1, val1, err1) = ok;
        Assert.True(isOk1);
        Assert.Equal("abc", val1);
        Assert.Null(err1);

        var fault = new Error("bad");
        var fail = Result.Fail<string>(fault);
        Assert.False(fail.TryGetValue(out string? failVal));
        Assert.Null(failVal);
        Assert.True(fail.TryGetValue(out Fault? failErr));
        Assert.Same(fault, failErr);
        Assert.True(fail.TryGetError(out Fault? failErr2));
        Assert.Same(fault, failErr2);

        var (isOk2, val2, err2) = fail;
        Assert.False(isOk2);
        Assert.Null(val2);
        Assert.Same(fault, err2);
    }

    [Fact]
    public void ValueOr_Overloads()
    {
        var ok = Result.Ok(5);
        var fail = Result.Fail<int>(new Error("err"));

        Assert.Equal(5, ok.ValueOr(99));
        Assert.Equal(99, fail.ValueOr(99));
        Assert.Equal(5, ok.ValueOr(_ => 123));
        Assert.Equal(3, fail.ValueOr(f => f.Message.Length));
        Assert.Equal(5, ok.ValueOr(10, static (s, _) => s));
        Assert.Equal(13, fail.ValueOr(10, static (s, f) => s + f.Message.Length));
    }

    [Fact]
    public void Ensure_Overloads()
    {
        var ok = Result.Ok(10);
        var err = new Error("too small");
        var alreadyFailed = Result.Fail<int>(new Error("original"));

        Assert.Equal(ok, ok.Ensure(v => v > 5, err));
        Assert.Same(err, ok.Ensure(v => v > 20, err).Error);
        Assert.Same(alreadyFailed.Error, alreadyFailed.Ensure(_ => false, err).Error);

        Assert.Equal(ok, ok.Ensure(v => v > 5, v => new Error($"bad:{v}")));
        Assert.Equal("bad:10", ok.Ensure(v => v > 20, v => new Error($"bad:{v}")).Error.Message);

        Assert.Equal(ok, ok.Ensure(5, static (min, v) => v > min, static (min, v) => new Error($"{v}<={min}")));
        Assert.Equal("10<=20", ok.Ensure(20, static (min, v) => v > min, static (min, v) => new Error($"{v}<={min}")).Error.Message);
    }

    [Fact]
    public void Map_Bind_Match_Switch_Tap_TapError_WithAndWithoutState()
    {
        var fault = new Error("fail");
        var ok = Result.Ok(4);
        var fail = Result.Fail<int>(fault);

        Assert.Equal(8, ok.Map(v => v * 2).GetValue());
        Assert.Equal(12, ok.Map(3, static (s, v) => s * v).GetValue());
        Assert.Same(fault, fail.Map(v => v * 2).Error);
        Assert.Same(fault, fail.Map(3, static (s, v) => s * v).Error);

        var newErr = new Error("mapped");
        Assert.Equal(ok, ok.MapError(_ => newErr));
        Assert.Same(newErr, fail.MapError(_ => newErr).Error);
        Assert.Equal(ok, ok.MapError(newErr, static (s, _) => s));
        Assert.Same(newErr, fail.MapError(newErr, static (s, _) => s).Error);

        Assert.Equal("4", ok.Bind(v => Result.Ok(v.ToString())).GetValue());
        Assert.Equal("14", ok.Bind(10, static (s, v) => Result.Ok((s + v).ToString())).GetValue());
        Assert.Same(fault, fail.Bind(v => Result.Ok(v.ToString())).Error);
        Assert.Same(fault, fail.Bind(10, static (s, v) => Result.Ok((s + v).ToString())).Error);

        Assert.True(ok.Bind(_ => Result.Ok()).IsSuccess);
        Assert.Same(newErr, ok.Bind(_ => Result.Fail(newErr)).Error);
        Assert.Same(fault, fail.Bind(_ => Result.Ok()).Error);

        Assert.Equal(40, ok.Match(v => v * 10, _ => -1));
        Assert.Equal(-1, fail.Match(v => v * 10, _ => -1));
        Assert.Equal(14, ok.Match(10, static (s, v) => s + v, static (s, _) => -s));
        Assert.Equal(-10, fail.Match(10, static (s, v) => s + v, static (s, _) => -s));

        var captured = new List<string>();
        ok.Switch(v => captured.Add($"v:{v}"), f => captured.Add($"f:{f.Message}"));
        fail.Switch(v => captured.Add($"v:{v}"), f => captured.Add($"f:{f.Message}"));
        ok.Switch(captured, static (c, v) => c.Add($"sv:{v}"), static (c, f) => c.Add($"sf:{f.Message}"));
        fail.Switch(captured, static (c, v) => c.Add($"sv:{v}"), static (c, f) => c.Add($"sf:{f.Message}"));
        Assert.Equal(["v:4", "f:fail", "sv:4", "sf:fail"], captured);

        captured.Clear();
        ok.Tap(v => captured.Add($"tap:{v}"))
          .Tap(captured, static (c, v) => c.Add($"stap:{v}"))
          .TapError(f => captured.Add($"err:{f.Message}"))
          .TapError(captured, static (c, f) => c.Add($"serr:{f.Message}"));
        fail.Tap(v => captured.Add($"tap:{v}"))
            .Tap(captured, static (c, v) => c.Add($"stap:{v}"))
            .TapError(f => captured.Add($"err:{f.Message}"))
            .TapError(captured, static (c, f) => c.Add($"serr:{f.Message}"));
        Assert.Equal(["tap:4", "stap:4", "err:fail", "serr:fail"], captured);
    }

    [Fact]
    public void Recover_OrElse_ToResult_And_ToTyped()
    {
        var fault = new Error("missing");
        var ok = Result.Ok(10);
        var fail = Result.Fail<int>(fault);

        Assert.Equal(10, ok.Recover(_ => 99).GetValue());
        Assert.Equal(99, fail.Recover(_ => 99).GetValue());
        Assert.Equal(10, ok.Recover(_ => Result.Ok(99)).GetValue());
        Assert.Equal(99, fail.Recover(_ => Result.Ok(99)).GetValue());
        Assert.Equal(10, ok.OrElse(Result.Ok(99)).GetValue());
        Assert.Equal(99, fail.OrElse(Result.Ok(99)).GetValue());
        Assert.Equal(99, fail.OrElse(_ => Result.Ok(99)).GetValue());

        Assert.True(ok.ToResult().IsSuccess);
        Assert.Same(fault, fail.ToResult().Error);

        var typedOk = ok.ToTyped(f => f.Message);
        Assert.True(typedOk.IsSuccess);
        Assert.Equal(10, typedOk.GetValue());

        var typedFail = fail.ToTyped(f => f.Message);
        Assert.True(typedFail.IsFailure);
        Assert.Equal("missing", typedFail.Error);
    }

    [Fact]
    public void ImplicitConversions_FromFaultCollections()
    {
        Fault[] arr = [new Error("a"), new Error("b")];
        Result<int> r1 = arr;
        Assert.IsType<AggregateError>(r1.Error);

        List<Fault> list = [new Error("c")];
        Result<int> r2 = list;
        Assert.IsType<AggregateError>(r2.Error);
    }

    [Fact]
    public void Equality_HashCode_ToString_And_NullFail()
    {
        Result<int> uninit1 = default;
        Result<int> uninit2 = default;
        Result<int> ok1 = 5;
        Result<int> ok2 = 5;
        Result<int> ok3 = 6;
        Result<int> f1 = Result.Fail<int>(new Error("x"));
        Result<int> f2 = Result.Fail<int>(new Error("x"));
        Result<int> f3 = Result.Fail<int>(new Error("y"));

        Assert.True(uninit1 == uninit2);
        Assert.True(ok1 == ok2);
        Assert.True(ok1 != ok3);
        Assert.True(f1 == f2);
        Assert.True(f1 != f3);
        Assert.True(ok1 != f1);
        Assert.True(ok1 != uninit1);
        Assert.Equal(ok1.GetHashCode(), ok2.GetHashCode());
        Assert.Equal(f1.GetHashCode(), f2.GetHashCode());
        Assert.Equal(0, uninit1.GetHashCode());
        Assert.Equal("Success(5)", ok1.ToString());
        Assert.Contains("x", f1.ToString());
        Assert.True(ok1.Equals((object)ok2));
        Assert.False(ok1.Equals("other"));

        Assert.Throws<ArgumentNullException>(() => Result<int>.Fail(null!));
        Assert.Throws<ArgumentNullException>(() => new Result<int>((Fault)null!));
    }

    [Fact]
    public void UnionSwitchPatternMatching_CoversAllStates()
    {
        static string Describe(Result<int> r) => r switch
        {
            int x => $"ok:{x}",
            Fault f => $"err:{f.Message}",
            null => "uninit",
        };

        Assert.Equal("ok:7", Describe(7));
        Assert.Equal("err:boom", Describe(Result.Fail<int>(new Error("boom"))));
        Assert.Equal("uninit", Describe(default));
    }
}
