namespace BetterErrors.Tests;

public sealed class ResultTests
{
    [Fact]
    public void Success_And_Ok_HaveExpectedState()
    {
        foreach (var result in new[] { Result.Success, Result.Ok(), new Result(Unit.Value) })
        {
            Assert.True(result.HasValue);
            Assert.True(result.IsSuccess);
            Assert.False(result.IsFailure);
            Assert.False(result.IsUninitialized);
            Assert.False(result.TryGetError(out var err));
            Assert.Null(err);
            Assert.True(result.TryGetValue(out Unit _));
            Assert.False(result.TryGetValue(out Fault? err2));
            Assert.Null(err2);
            Assert.Throws<InvalidOperationException>(() => _ = result.Error);
            result.EnsureSuccess();
            Assert.Equal("Success", result.ToString());
        }
    }

    [Fact]
    public void Fail_HasExpectedState()
    {
        var fault = new Error("boom", "Op.Failed");
        Result result = Result.Fail(fault);

        Assert.True(result.HasValue);
        Assert.False(result.IsSuccess);
        Assert.True(result.IsFailure);
        Assert.False(result.IsUninitialized);
        Assert.Same(fault, result.Error);
        Assert.True(result.TryGetError(out var err));
        Assert.Same(fault, err);
        Assert.True(result.TryGetValue(out Fault? err2));
        Assert.Same(fault, err2);
        Assert.False(result.TryGetValue(out Unit _));

        var ex = Assert.Throws<InvalidOperationException>(() => result.EnsureSuccess());
        Assert.Contains("boom", ex.Message);
        Assert.Contains(fault.ToString(), result.ToString());
    }

    [Fact]
    public void Fail_WithNull_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Result.Fail(null!));
        Assert.Throws<ArgumentNullException>(() => new Result((Fault)null!));
    }

    [Fact]
    public void Default_IsUninitializedAndSafe()
    {
        Result result = default;

        Assert.False(result.HasValue);
        Assert.False(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.True(result.IsUninitialized);
        Assert.False(result.TryGetError(out var err));
        Assert.Null(err);
        Assert.False(result.TryGetValue(out Unit _));
        Assert.False(result.TryGetValue(out Fault? err2));
        Assert.Null(err2);
        Assert.Equal("Uninitialized", result.ToString());

        Assert.Throws<InvalidOperationException>(() => _ = result.Error);
        Assert.Throws<InvalidOperationException>(() => result.EnsureSuccess());
        Assert.Throws<InvalidOperationException>(() => result.Deconstruct(out _, out _));
        Assert.Throws<InvalidOperationException>(() => result.Match(() => 1, _ => 2));
        Assert.Throws<InvalidOperationException>(() => result.Match(10, static s => s, static (s, _) => s));
        Assert.Throws<InvalidOperationException>(() => result.Switch(() => { }, _ => { }));
        Assert.Throws<InvalidOperationException>(() => result.Switch(10, static _ => { }, static (_, _) => { }));
        Assert.Throws<InvalidOperationException>(() => result.Map(() => 1));
        Assert.Throws<InvalidOperationException>(() => result.Map(1, static s => s));
        Assert.Throws<InvalidOperationException>(() => result.Bind(() => Result.Ok()));
        Assert.Throws<InvalidOperationException>(() => result.Bind(() => Result.Ok(1)));
        Assert.Throws<InvalidOperationException>(() => result.MapError(f => f));
        Assert.Throws<InvalidOperationException>(() => result.MapError(1, static (_, f) => f));
        Assert.Throws<InvalidOperationException>(() => result.Tap(() => { }));
        Assert.Throws<InvalidOperationException>(() => result.TapError(_ => { }));
        Assert.Throws<InvalidOperationException>(() => result.Recover(_ => Result.Ok()));
        Assert.Throws<InvalidOperationException>(() => result.OrElse(Result.Ok()));
        Assert.Throws<InvalidOperationException>(() => result.OrElse(_ => Result.Ok()));
        Assert.Throws<InvalidOperationException>(() => result.ToResult(42));
    }

    [Fact]
    public void UnionSwitchPatternMatching_CoversAllStates()
    {
        static string Describe(Result r) => r switch
        {
            Unit => "ok",
            Fault f => $"err:{f.Message}",
            null => "uninit",
        };

        Assert.Equal("ok", Describe(Result.Ok()));
        Assert.Equal("err:nope", Describe(Result.Fail(new Error("nope"))));
        Assert.Equal("uninit", Describe(default));
    }

    [Fact]
    public void Deconstruct_WorksForSuccessAndFailure()
    {
        var (ok, okErr) = Result.Ok();
        Assert.True(ok);
        Assert.Null(okErr);

        var fault = new Error("bad");
        var (fail, failErr) = Result.Fail(fault);
        Assert.False(fail);
        Assert.Same(fault, failErr);
    }

    [Fact]
    public void Match_And_Switch_WithAndWithoutState()
    {
        var ok = Result.Ok();
        var fault = new Error("x");
        var fail = Result.Fail(fault);

        Assert.Equal("ok", ok.Match(() => "ok", f => f.Message));
        Assert.Equal("x", fail.Match(() => "ok", f => f.Message));
        Assert.Equal(42, ok.Match(42, static s => s, static (s, _) => s + 1));
        Assert.Equal(43, fail.Match(42, static s => s, static (s, _) => s + 1));

        var okCalled = false;
        var failCalled = false;
        ok.Switch(() => okCalled = true, _ => failCalled = true);
        Assert.True(okCalled);
        Assert.False(failCalled);

        okCalled = false;
        fail.Switch(() => okCalled = true, _ => failCalled = true);
        Assert.False(okCalled);
        Assert.True(failCalled);

        var log = new List<string>();
        ok.Switch(log, static l => l.Add("ok"), static (l, f) => l.Add(f.Message));
        fail.Switch(log, static l => l.Add("ok"), static (l, f) => l.Add(f.Message));
        Assert.Equal(["ok", "x"], log);
    }

    [Fact]
    public void Map_MapError_Bind_And_ToResult()
    {
        var fault = new Error("e1");
        var replacement = new Error("e2");
        var ok = Result.Ok();
        var fail = Result.Fail(fault);

        Assert.Equal(10, ok.Map(() => 10).GetValue());
        Assert.Same(fault, fail.Map(() => 10).Error);
        Assert.Equal(20, ok.Map(20, static s => s).GetValue());
        Assert.Same(fault, fail.Map(20, static s => s).Error);

        Assert.True(ok.MapError(_ => replacement).IsSuccess);
        Assert.Same(replacement, fail.MapError(_ => replacement).Error);
        Assert.True(ok.MapError(replacement, static (s, _) => s).IsSuccess);
        Assert.Same(replacement, fail.MapError(replacement, static (s, _) => s).Error);

        Assert.True(ok.Bind(() => Result.Ok()).IsSuccess);
        Assert.Same(replacement, ok.Bind(() => Result.Fail(replacement)).Error);
        Assert.Same(fault, fail.Bind(() => Result.Ok()).Error);

        Assert.Equal("hi", ok.Bind(() => Result.Ok("hi")).GetValue());
        Assert.Same(fault, fail.Bind(() => Result.Ok("hi")).Error);

        Assert.Equal(99, ok.ToResult(99).GetValue());
        Assert.Same(fault, fail.ToResult(99).Error);
    }

    [Fact]
    public void Tap_TapError_Recover_And_OrElse()
    {
        var fault = new Error("e1");
        var ok = Result.Ok();
        var fail = Result.Fail(fault);

        var okTaps = 0;
        var errTaps = 0;

        Assert.Equal(ok, ok.Tap(() => okTaps++).TapError(_ => errTaps++));
        Assert.Equal(1, okTaps);
        Assert.Equal(0, errTaps);

        Assert.Equal(fail, fail.Tap(() => okTaps++).TapError(f =>
        {
            Assert.Same(fault, f);
            errTaps++;
        }));
        Assert.Equal(1, okTaps);
        Assert.Equal(1, errTaps);

        Assert.True(ok.Recover(_ => Result.Fail(new Error("unused"))).IsSuccess);
        Assert.True(fail.Recover(_ => Result.Ok()).IsSuccess);

        var fallbackFail = Result.Fail(new Error("fallback"));
        Assert.True(ok.OrElse(fallbackFail).IsSuccess);
        Assert.Equal(fallbackFail, fail.OrElse(fallbackFail));
        Assert.True(fail.OrElse(_ => Result.Ok()).IsSuccess);
    }

    [Fact]
    public void Try_TryAsync_And_TryValueAsync()
    {
        Assert.True(Result.Try(() => { }).IsSuccess);
        var exResult = Result.Try(() => throw new InvalidOperationException("boom"));
        Assert.True(exResult.IsFailure);
        Assert.Equal("boom", exResult.Error.Message);

        var mapped = Result.Try(
            () => throw new InvalidOperationException("boom"),
            ex => new ConflictError(ex.Message));
        Assert.IsType<ConflictError>(mapped.Error);

        Assert.Equal(42, Result.Try(() => 42).GetValue());
        var exValResult = Result.Try<int>(() => throw new ArgumentException("bad"));
        Assert.True(exValResult.IsFailure);
        Assert.Equal("bad", exValResult.Error.Message);
    }

    [Fact]
    public async Task TryAsync_And_TryValueAsync_CaptureResultsAndExceptions()
    {
        var ok = await Result.TryAsync(async () => await Task.Yield());
        Assert.True(ok.IsSuccess);

        var fail = await Result.TryAsync(async () =>
        {
            await Task.Yield();
            throw new TimeoutException("slow");
        }, ex => new TimeoutError(ex.Message));
        Assert.IsType<TimeoutError>(fail.Error);

        var okVal = await Result.TryAsync(async () =>
        {
            await Task.Yield();
            return "done";
        });
        Assert.Equal("done", okVal.GetValue());

        var failVal = await Result.TryAsync<string>(async () =>
        {
            await Task.Yield();
            throw new InvalidOperationException("nope");
        });
        Assert.True(failVal.IsFailure);
        Assert.Equal("nope", failVal.Error.Message);

        var vOk = await Result.TryValueAsync(() => ValueTask.CompletedTask);
        Assert.True(vOk.IsSuccess);

        var vFail = await Result.TryValueAsync(() => ValueTask.FromException(new InvalidOperationException("vfail")));
        Assert.True(vFail.IsFailure);

        var vOkVal = await Result.TryValueAsync(() => ValueTask.FromResult(7));
        Assert.Equal(7, vOkVal.GetValue());

        var vFailVal = await Result.TryValueAsync(() => ValueTask.FromException<int>(new InvalidOperationException("vfail2")));
        Assert.True(vFailVal.IsFailure);
        Assert.Equal("vfail2", vFailVal.Error.Message);
    }

    [Fact]
    public void Combine_And_FirstFailure_SpanAndEnumerable()
    {
        var e1 = new Error("first");
        var e2 = new Error("second");

        Assert.True(Result.Combine([]).IsSuccess);
        Assert.True(Result.Combine(Result.Ok(), Result.Ok()).IsSuccess);
        Assert.Same(e1, Result.Combine(Result.Ok(), Result.Fail(e1), Result.Ok()).Error);

        var agg = Assert.IsType<AggregateError>(Result.Combine(Result.Fail(e1), Result.Ok(), Result.Fail(e2)).Error);
        Assert.Equal(2, agg.Errors.Length);
        Assert.Same(e1, agg.Errors[0]);
        Assert.Same(e2, agg.Errors[1]);

        IEnumerable<Result> seq = [Result.Fail(e1), Result.Fail(e2)];
        var aggSeq = Assert.IsType<AggregateError>(Result.Combine(seq).Error);
        Assert.Equal(2, aggSeq.Errors.Length);

        Assert.True(Result.Combine(Array.Empty<Result>().AsEnumerable()).IsSuccess);
        Assert.Same(e2, Result.Combine(new[] { Result.Ok(), Result.Fail(e2) }.AsEnumerable()).Error);
        Assert.Throws<InvalidOperationException>(() => Result.Combine(Result.Ok(), default));
        Assert.Throws<InvalidOperationException>(() => Result.Combine(new Result[] { default }.AsEnumerable()));
        Assert.Throws<ArgumentNullException>(() => Result.Combine((IEnumerable<Result>)null!));

        Assert.True(Result.FirstFailure(Result.Ok(), Result.Ok()).IsSuccess);
        Assert.Same(e1, Result.FirstFailure(Result.Ok(), Result.Fail(e1), Result.Fail(e2)).Error);
        Assert.True(Result.FirstFailure(Array.Empty<Result>().AsEnumerable()).IsSuccess);
        Assert.Same(e1, Result.FirstFailure(seq).Error);
        Assert.Throws<InvalidOperationException>(() => Result.FirstFailure(default, Result.Ok()));
        Assert.Throws<InvalidOperationException>(() => Result.FirstFailure(new Result[] { default }.AsEnumerable()));
        Assert.Throws<ArgumentNullException>(() => Result.FirstFailure((IEnumerable<Result>)null!));
    }

    [Fact]
    public void ImplicitConversions_FromFaultArrayAndList()
    {
        Fault[] arr = [new Error("a"), new Error("b")];
        Result r1 = arr;
        var agg1 = Assert.IsType<AggregateError>(r1.Error);
        Assert.Equal(2, agg1.Errors.Length);

        List<Fault> list = [new Error("c")];
        Result r2 = list;
        var agg2 = Assert.IsType<AggregateError>(r2.Error);
        Assert.Single(agg2.Errors);
    }

    [Fact]
    public void Equality_HashCode_And_Operators()
    {
        Result uninit1 = default;
        Result uninit2 = default;
        Result ok1 = Result.Ok();
        Result ok2 = Result.Success;
        var e1 = new Error("same");
        var e2 = new Error("same");
        var e3 = new Error("diff");
        Result f1 = Result.Fail(e1);
        Result f2 = Result.Fail(e2);
        Result f3 = Result.Fail(e3);

        Assert.True(uninit1 == uninit2);
        Assert.True(ok1 == ok2);
        Assert.True(f1 == f2);
        Assert.True(f1 != f3);
        Assert.True(ok1 != uninit1);
        Assert.True(ok1 != f1);
        Assert.True(f1 != uninit1);
        Assert.Equal(ok1.GetHashCode(), ok2.GetHashCode());
        Assert.Equal(f1.GetHashCode(), f2.GetHashCode());
        Assert.Equal(0, uninit1.GetHashCode());
        Assert.True(f1.Equals((object)f2));
        Assert.False(f1.Equals("not a result"));
    }

    [Fact]
    public void NullDelegates_ThrowArgumentNullException()
    {
        var ok = Result.Ok();
        Assert.Throws<ArgumentNullException>(() => ok.Match<int>(null!, _ => 0));
        Assert.Throws<ArgumentNullException>(() => ok.Match(() => 0, null!));
        Assert.Throws<ArgumentNullException>(() => ok.Switch(null!, _ => { }));
        Assert.Throws<ArgumentNullException>(() => ok.Switch(() => { }, null!));
        Assert.Throws<ArgumentNullException>(() => ok.Map<int>(null!));
        Assert.Throws<ArgumentNullException>(() => ok.Bind(null!));
        Assert.Throws<ArgumentNullException>(() => ok.Bind<int>(null!));
        Assert.Throws<ArgumentNullException>(() => ok.MapError(null!));
        Assert.Throws<ArgumentNullException>(() => ok.Tap(null!));
        Assert.Throws<ArgumentNullException>(() => ok.TapError(null!));
        Assert.Throws<ArgumentNullException>(() => ok.Recover(null!));
        Assert.Throws<ArgumentNullException>(() => Result.Try((Action)null!));
        Assert.Throws<ArgumentNullException>(() => Result.Try<int>(null!));
    }
}
