namespace BetterErrors.Tests;

public sealed class ResultAsyncTests
{
    [Fact]
    public async Task SyncResultOfT_AsyncExtensions_WorkAcrossStates()
    {
        var fault = new Error("fail");
        var ok = Result.Ok(5);
        var fail = Result.Fail<int>(fault);
        Result<int> uninit = default;

        Assert.Equal(10, (await ok.MapAsync(v => Task.FromResult(v * 2))).GetValue());
        Assert.Same(fault, (await fail.MapAsync(v => Task.FromResult(v * 2))).Error);
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninit.MapAsync(v => Task.FromResult(v * 2)));

        Assert.Equal(15, (await ok.MapAsync(v => ValueTask.FromResult(v * 3))).GetValue());
        Assert.Same(fault, (await fail.MapAsync(v => ValueTask.FromResult(v * 3))).Error);
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await uninit.MapAsync(v => ValueTask.FromResult(v * 3)));

        Assert.Equal("5", (await ok.BindAsync(v => Task.FromResult(Result.Ok(v.ToString())))).GetValue());
        Assert.Same(fault, (await fail.BindAsync(v => Task.FromResult(Result.Ok(v.ToString())))).Error);
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninit.BindAsync(v => Task.FromResult(Result.Ok(v.ToString()))));

        Assert.Equal("5", (await ok.BindAsync(v => ValueTask.FromResult(Result.Ok(v.ToString())))).GetValue());
        Assert.Same(fault, (await fail.BindAsync(v => ValueTask.FromResult(Result.Ok(v.ToString())))).Error);
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await uninit.BindAsync(v => ValueTask.FromResult(Result.Ok(v.ToString()))));

        var err = new Error("too small");
        Assert.Equal(ok, await ok.EnsureAsync(v => Task.FromResult(v > 1), err));
        Assert.Same(err, (await ok.EnsureAsync(v => Task.FromResult(v > 10), err)).Error);
        Assert.Same(fault, (await fail.EnsureAsync(v => Task.FromResult(false), err)).Error);
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninit.EnsureAsync(v => Task.FromResult(true), err));
    }

    [Fact]
    public async Task TaskOfVoidResult_Extensions_WorkAcrossStates()
    {
        var fault = new Error("void-fail");
        var mappedErr = new Error("mapped");
        var okTask = Task.FromResult(Result.Ok());
        var failTask = Task.FromResult(Result.Fail(fault));
        var uninitTask = Task.FromResult<Result>(default);

        Assert.Equal(1, (await okTask.MapAsync(() => 1)).GetValue());
        Assert.Same(fault, (await failTask.MapAsync(() => 1)).Error);
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninitTask.MapAsync(() => 1));

        Assert.Equal(2, (await okTask.MapAsync(() => Task.FromResult(2))).GetValue());
        Assert.Same(fault, (await failTask.MapAsync(() => Task.FromResult(2))).Error);
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninitTask.MapAsync(() => Task.FromResult(2)));

        Assert.True((await okTask.BindAsync(() => Task.FromResult(Result.Ok()))).IsSuccess);
        Assert.Same(fault, (await failTask.BindAsync(() => Task.FromResult(Result.Ok()))).Error);
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninitTask.BindAsync(() => Task.FromResult(Result.Ok())));

        Assert.Equal("ok", (await okTask.BindAsync(() => Task.FromResult(Result.Ok("ok")))).GetValue());
        Assert.Same(fault, (await failTask.BindAsync(() => Task.FromResult(Result.Ok("ok")))).Error);
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninitTask.BindAsync(() => Task.FromResult(Result.Ok("ok"))));

        Assert.Equal("ok", await okTask.MatchAsync(() => "ok", f => f.Message));
        Assert.Equal("void-fail", await failTask.MatchAsync(() => "ok", f => f.Message));
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninitTask.MatchAsync(() => "ok", f => f.Message));

        var hit = string.Empty;
        await okTask.SwitchAsync(() => hit = "ok", f => hit = f.Message);
        Assert.Equal("ok", hit);
        await failTask.SwitchAsync(() => hit = "ok", f => hit = f.Message);
        Assert.Equal("void-fail", hit);
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninitTask.SwitchAsync(() => { }, _ => { }));

        var taps = 0;
        var errTaps = 0;
        await okTask.TapAsync(() => taps++).TapErrorAsync(_ => errTaps++);
        await failTask.TapAsync(() => taps++).TapErrorAsync(_ => errTaps++);
        Assert.Equal(1, taps);
        Assert.Equal(1, errTaps);
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninitTask.TapAsync(() => { }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninitTask.TapErrorAsync(_ => { }));

        Assert.True((await okTask.MapErrorAsync(_ => mappedErr)).IsSuccess);
        Assert.Same(mappedErr, (await failTask.MapErrorAsync(_ => mappedErr)).Error);
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninitTask.MapErrorAsync(_ => mappedErr));
    }

    [Fact]
    public async Task TaskOfResultOfT_Extensions_WorkAcrossStates()
    {
        var fault = new Error("t-fail");
        var mappedErr = new Error("mapped");
        var okTask = Task.FromResult(Result.Ok(4));
        var failTask = Task.FromResult(Result.Fail<int>(fault));
        var uninitTask = Task.FromResult<Result<int>>(default);

        Assert.Equal(8, (await okTask.MapAsync(v => v * 2)).GetValue());
        Assert.Same(fault, (await failTask.MapAsync(v => v * 2)).Error);
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninitTask.MapAsync(v => v * 2));

        Assert.Equal(12, (await okTask.MapAsync(v => Task.FromResult(v * 3))).GetValue());
        Assert.Same(fault, (await failTask.MapAsync(v => Task.FromResult(v * 3))).Error);
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninitTask.MapAsync(v => Task.FromResult(v * 3)));

        Assert.Equal("4", (await okTask.BindAsync(v => Result.Ok(v.ToString()))).GetValue());
        Assert.Same(fault, (await failTask.BindAsync(v => Result.Ok(v.ToString()))).Error);
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninitTask.BindAsync(v => Result.Ok(v.ToString())));

        Assert.Equal("4", (await okTask.BindAsync(v => Task.FromResult(Result.Ok(v.ToString())))).GetValue());
        Assert.Same(fault, (await failTask.BindAsync(v => Task.FromResult(Result.Ok(v.ToString())))).Error);
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninitTask.BindAsync(v => Task.FromResult(Result.Ok(v.ToString()))));

        Assert.True((await okTask.BindAsync(_ => Task.FromResult(Result.Ok()))).IsSuccess);
        Assert.Same(fault, (await failTask.BindAsync(_ => Task.FromResult(Result.Ok()))).Error);
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninitTask.BindAsync(_ => Task.FromResult(Result.Ok())));

        Assert.Equal(40, await okTask.MatchAsync(v => v * 10, _ => -1));
        Assert.Equal(-1, await failTask.MatchAsync(v => v * 10, _ => -1));
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninitTask.MatchAsync(v => v, _ => -1));

        Assert.Equal(40, await okTask.MatchAsync(v => Task.FromResult(v * 10), _ => Task.FromResult(-1)));
        Assert.Equal(-1, await failTask.MatchAsync(v => Task.FromResult(v * 10), _ => Task.FromResult(-1)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninitTask.MatchAsync(v => Task.FromResult(v), _ => Task.FromResult(-1)));

        var hit = string.Empty;
        await okTask.SwitchAsync(v => hit = $"ok:{v}", f => hit = f.Message);
        Assert.Equal("ok:4", hit);
        await failTask.SwitchAsync(v => hit = $"ok:{v}", f => hit = f.Message);
        Assert.Equal("t-fail", hit);
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninitTask.SwitchAsync(_ => { }, _ => { }));

        var taps = 0;
        var asyncTaps = 0;
        var errTaps = 0;
        await okTask.TapAsync(_ => taps++).TapAsync(_ =>
        {
            asyncTaps++;
            return Task.CompletedTask;
        }).TapErrorAsync(_ => errTaps++);
        await failTask.TapAsync(_ => taps++).TapAsync(_ =>
        {
            asyncTaps++;
            return Task.CompletedTask;
        }).TapErrorAsync(_ => errTaps++);
        Assert.Equal(1, taps);
        Assert.Equal(1, asyncTaps);
        Assert.Equal(1, errTaps);
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninitTask.TapAsync(_ => { }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninitTask.TapErrorAsync(_ => { }));

        Assert.True((await okTask.EnsureAsync(v => v > 0, mappedErr)).IsSuccess);
        Assert.Same(mappedErr, (await okTask.EnsureAsync(v => v < 0, mappedErr)).Error);
        Assert.True((await okTask.EnsureAsync(v => Task.FromResult(v > 0), mappedErr)).IsSuccess);
        Assert.Same(mappedErr, (await okTask.EnsureAsync(v => Task.FromResult(v < 0), mappedErr)).Error);
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninitTask.EnsureAsync(v => v > 0, mappedErr));
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninitTask.EnsureAsync(v => Task.FromResult(v > 0), mappedErr));

        Assert.True((await okTask.MapErrorAsync(_ => mappedErr)).IsSuccess);
        Assert.Same(mappedErr, (await failTask.MapErrorAsync(_ => mappedErr)).Error);
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninitTask.MapErrorAsync(_ => mappedErr));

        Assert.Equal(4, (await okTask.RecoverAsync(_ => 99)).GetValue());
        Assert.Equal(99, (await failTask.RecoverAsync(_ => 99)).GetValue());
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninitTask.RecoverAsync(_ => 99));

        Assert.Equal(4, (await okTask.RecoverAsync(_ => Task.FromResult(Result.Ok(99)))).GetValue());
        Assert.Equal(99, (await failTask.RecoverAsync(_ => Task.FromResult(Result.Ok(99)))).GetValue());
        Assert.Equal(4, (await okTask.OrElseAsync(_ => Task.FromResult(Result.Ok(99)))).GetValue());
        Assert.Equal(99, (await failTask.OrElseAsync(_ => Task.FromResult(Result.Ok(99)))).GetValue());

        await Assert.ThrowsAsync<InvalidOperationException>(() => uninitTask.TapAsync(_ => Task.CompletedTask));
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninitTask.RecoverAsync(_ => Task.FromResult(Result.Ok(99))));
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninitTask.OrElseAsync(_ => Task.FromResult(Result.Ok(99))));
    }

    [Fact]
    public async Task ValueTaskOfResultOfT_Extensions_WorkAcrossStates()
    {
        var fault = new Error("vt-fail");
        ValueTask<Result<int>> OkVt() => ValueTask.FromResult(Result.Ok(6));
        ValueTask<Result<int>> FailVt() => ValueTask.FromResult(Result.Fail<int>(fault));
        ValueTask<Result<int>> UninitVt() => ValueTask.FromResult<Result<int>>(default);

        Assert.Equal(12, (await OkVt().MapAsync(v => v * 2)).GetValue());
        Assert.Same(fault, (await FailVt().MapAsync(v => v * 2)).Error);
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await UninitVt().MapAsync(v => v * 2));

        Assert.Equal(18, (await OkVt().MapAsync(v => ValueTask.FromResult(v * 3))).GetValue());
        Assert.Same(fault, (await FailVt().MapAsync(v => ValueTask.FromResult(v * 3))).Error);
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await UninitVt().MapAsync(v => ValueTask.FromResult(v * 3)));

        Assert.Equal("6", (await OkVt().BindAsync(v => ValueTask.FromResult(Result.Ok(v.ToString())))).GetValue());
        Assert.Same(fault, (await FailVt().BindAsync(v => ValueTask.FromResult(Result.Ok(v.ToString())))).Error);
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await UninitVt().BindAsync(v => ValueTask.FromResult(Result.Ok(v.ToString()))));

        Assert.Equal(60, await OkVt().MatchAsync(v => v * 10, _ => -1));
        Assert.Equal(-1, await FailVt().MatchAsync(v => v * 10, _ => -1));
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await UninitVt().MatchAsync(v => v, _ => -1));

        Assert.Equal(6, (await OkVt().RecoverAsync(_ => ValueTask.FromResult(Result.Ok(99)))).GetValue());
        Assert.Equal(99, (await FailVt().RecoverAsync(_ => ValueTask.FromResult(Result.Ok(99)))).GetValue());

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await UninitVt().RecoverAsync(_ => ValueTask.FromResult(Result.Ok(99))));
    }

    [Fact]
    public async Task TaskOfTypedResult_Extensions_WorkAcrossStates()
    {
        var okTask = Task.FromResult(Result<int, string>.Ok(3));
        var failTask = Task.FromResult(Result<int, string>.Fail("bad"));
        var uninitTask = Task.FromResult<Result<int, string>>(default);

        Assert.Equal(6, (await okTask.MapAsync(v => v * 2)).GetValue());
        Assert.Equal("bad", (await failTask.MapAsync(v => v * 2)).Error);
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninitTask.MapAsync(v => v * 2));

        Assert.Equal(9, (await okTask.MapAsync(v => Task.FromResult(v * 3))).GetValue());
        Assert.Equal("bad", (await failTask.MapAsync(v => Task.FromResult(v * 3))).Error);
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninitTask.MapAsync(v => Task.FromResult(v * 3)));

        Assert.Equal("3", (await okTask.BindAsync(v => Task.FromResult(Result<string, string>.Ok(v.ToString())))).GetValue());
        Assert.Equal("bad", (await failTask.BindAsync(v => Task.FromResult(Result<string, string>.Ok(v.ToString())))).Error);
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninitTask.BindAsync(v => Task.FromResult(Result<string, string>.Ok(v.ToString()))));

        Assert.Equal(30, await okTask.MatchAsync(v => v * 10, _ => -1));
        Assert.Equal(-1, await failTask.MatchAsync(v => v * 10, _ => -1));
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninitTask.MatchAsync(v => v, _ => -1));

        Assert.Equal(3, (await okTask.MapErrorAsync(e => e.Length)).GetValue());
        Assert.Equal(3, (await failTask.MapErrorAsync(e => e.Length)).Error);
        await Assert.ThrowsAsync<InvalidOperationException>(() => uninitTask.MapErrorAsync(e => e.Length));
    }
}
