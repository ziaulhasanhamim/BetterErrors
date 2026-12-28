using Xunit;

namespace BetterErrors.Analyzers.Tests;

public sealed class ResultUsageAnalyzerTests
{
    [Fact]
    public async Task BE0001_ReportsIgnoredResultTypes()
    {
        const string source = """
            using System.Threading.Tasks;
            using BetterErrors;

            public static class Sample
            {
                static Result GetResult() => Result.Ok();
                static Result<int> GetResultInt() => Result<int>.Ok(1);
                static Result<int, string> GetResultTyped() => Result<int, string>.Ok(1);
                static Task<Result> GetResultAsync() => Task.FromResult(Result.Ok());
                static ValueTask<Result<int>> GetResultIntAsync() => ValueTask.FromResult(Result<int>.Ok(1));

                public static async Task Run()
                {
                    GetResult();
                    GetResultInt();
                    GetResultTyped();
                    Result.Ok();
                    Result<int>.Ok(1);
                    await GetResultAsync();
                    await GetResultIntAsync().ConfigureAwait(false);
                    new Result<int>(42);
                }
            }
            """;

        var diagnostics = await AnalyzerTestHarness.AnalyzeAsync(source);

        Assert.Equal(8, diagnostics.Length);
        AnalyzerTestHarness.AssertDiagnostic(diagnostics[0], "BE0001", 14, "GetResult()");
        AnalyzerTestHarness.AssertDiagnostic(diagnostics[1], "BE0001", 15, "GetResultInt()");
        AnalyzerTestHarness.AssertDiagnostic(diagnostics[2], "BE0001", 16, "GetResultTyped()");
        AnalyzerTestHarness.AssertDiagnostic(diagnostics[3], "BE0001", 17, "Result.Ok()");
        AnalyzerTestHarness.AssertDiagnostic(diagnostics[4], "BE0001", 18, "Result<int>.Ok(1)");
        AnalyzerTestHarness.AssertDiagnostic(diagnostics[5], "BE0001", 19, "await GetResultAsync()");
        AnalyzerTestHarness.AssertDiagnostic(diagnostics[6], "BE0001", 20, "await GetResultIntAsync().ConfigureAwait(false)");
        AnalyzerTestHarness.AssertDiagnostic(diagnostics[7], "BE0001", 21, "new Result<int>(42)");
    }

    [Fact]
    public async Task BE0001_NoFalsePositivesForHandledOrDiscardedResults()
    {
        const string source = """
            using System;
            using System.Threading.Tasks;
            using BetterErrors;

            public static class Sample
            {
                static Result GetResult() => Result.Ok();
                static Result<int> GetResultInt() => Result<int>.Ok(1);
                static Task<Result> GetResultAsync() => Task.FromResult(Result.Ok());
                static int GetNumber() => 42;

                public static async Task<Result> Run()
                {
                    _ = GetResult();
                    _ = await GetResultAsync();
                    var r = GetResult();
                    GetResult().EnsureSuccess();
                    GetResultInt().GetValue();
                    GetResultInt().Switch(_ => { }, _ => { });
                    GetNumber();
                    Action callback = () => GetResult();
                    _ = callback;
                    return r;
                }
            }
            """;

        await AnalyzerTestHarness.AssertNoDiagnosticsAsync(source);
    }

    [Fact]
    public async Task BE0003_ReportsDefaultResultExpressionsAndLiterals()
    {
        const string source = """
            using BetterErrors;

            public static class Sample
            {
                static void Accept(Result<int> value) => _ = value;
                static void Optional(Result<int> value = default) => _ = value;

                public static Result<int> Run()
                {
                    Result a = default(Result);
                    Result<int> b = default(Result<int>);
                    Result<int, string> c = default(Result<int, string>);
                    Result d = default;
                    Result<int> e = default;
                    var f = default(Result<int>);
                    e = default;
                    Accept(default);
                    _ = (a, b, c, d, e, f);
                    Optional();
                    return default;
                }
            }
            """;

        var diagnostics = await AnalyzerTestHarness.AnalyzeAsync(source);

        Assert.Equal(10, diagnostics.Length);
        AnalyzerTestHarness.AssertDiagnostic(diagnostics[0], "BE0003", 6, "default", "Result<int>");
        AnalyzerTestHarness.AssertDiagnostic(diagnostics[1], "BE0003", 10, "default(Result)", "Result");
        AnalyzerTestHarness.AssertDiagnostic(diagnostics[2], "BE0003", 11, "default(Result<int>)", "Result<int>");
        AnalyzerTestHarness.AssertDiagnostic(diagnostics[3], "BE0003", 12, "default(Result<int, string>)", "Result<int, string>");
        AnalyzerTestHarness.AssertDiagnostic(diagnostics[4], "BE0003", 13, "default", "Result");
        AnalyzerTestHarness.AssertDiagnostic(diagnostics[5], "BE0003", 14, "default", "Result<int>");
        AnalyzerTestHarness.AssertDiagnostic(diagnostics[6], "BE0003", 15, "default(Result<int>)", "Result<int>");
        AnalyzerTestHarness.AssertDiagnostic(diagnostics[7], "BE0003", 16, "default", "Result<int>");
        AnalyzerTestHarness.AssertDiagnostic(diagnostics[8], "BE0003", 17, "default", "Result<int>");
        AnalyzerTestHarness.AssertDiagnostic(diagnostics[9], "BE0003", 20, "default", "Result<int>");
    }

    [Fact]
    public async Task BE0003_NoFalsePositivesForOutParametersNullableOrNonResultDefaults()
    {
        const string source = """
            using BetterErrors;

            public static class Sample
            {
                public static bool TryGet(out Result<int> result)
                {
                    result = default;
                    return false;
                }

                public static Result<int>? Run()
                {
                    Result r = Result.Ok();
                    Result<int> ri = Result<int>.Ok(1);
                    Result<int, string> rt = Result<int, string>.Ok(1);
                    Result<int>? maybe = default;
                    int x = default;
                    string? s = default;
                    _ = (r, ri, rt, x, s);
                    return maybe;
                }
            }
            """;

        await AnalyzerTestHarness.AssertNoDiagnosticsAsync(source);
    }

    [Fact]
    public async Task BE0007_ReportsDirectValueReads()
    {
        const string source = """
            using BetterErrors;

            public static class Sample
            {
                static Result<int> GetResultInt() => Result<int>.Ok(1);

                public static void Run()
                {
                    Result r = Result.Ok();
                    Result<int> ri = Result<int>.Ok(1);
                    Result<int, string> rt = Result<int, string>.Ok(1);

                    var v1 = r.Value;
                    var v2 = ri.Value;
                    var v3 = rt.Value;
                    var v4 = GetResultInt().Value;
                    if (ri is { Value: int x })
                    {
                        _ = x;
                    }

                    _ = (v1, v2, v3, v4);
                }
            }
            """;

        var diagnostics = await AnalyzerTestHarness.AnalyzeAsync(source);

        Assert.Equal(5, diagnostics.Length);
        AnalyzerTestHarness.AssertDiagnostic(diagnostics[0], "BE0007", 13, "r.Value", "TryGetError");
        AnalyzerTestHarness.AssertDiagnostic(diagnostics[1], "BE0007", 14, "ri.Value", "GetValue()");
        AnalyzerTestHarness.AssertDiagnostic(diagnostics[2], "BE0007", 15, "rt.Value", "GetValue()");
        AnalyzerTestHarness.AssertDiagnostic(diagnostics[3], "BE0007", 16, "GetResultInt().Value", "GetValue()");
        AnalyzerTestHarness.AssertDiagnostic(diagnostics[4], "BE0007", 17, "Value", "GetValue()");
    }

    [Fact]
    public async Task BE0007_NoFalsePositivesForPatternMatchingSafeAccessorsOrOtherValueProperties()
    {
        const string source = """
            using BetterErrors;

            public readonly record struct CustomBox(int Value);

            public static class Sample
            {
                public static string Run()
                {
                    Result r = Result.Ok();
                    Result<int> ri = Result<int>.Ok(1);
                    Result<int, string> rt = Result<int, string>.Ok(1);

                    var a = ri.GetValue();
                    var b = rt.GetValue();
                    _ = ri.TryGetValue(out int c);
                    _ = r.TryGetError(out var e);
                    _ = r.IsSuccess;

                    var s1 = r switch
                    {
                        Unit => "ok",
                        Fault f => f.Message,
                    };

                    var s2 = ri switch
                    {
                        int v => v.ToString(),
                        Fault f => f.Message,
                    };

                    var s3 = rt switch
                    {
                        int v => v.ToString(),
                        string err => err,
                    };

                    if (ri is int matched)
                    {
                        _ = matched;
                    }

                    if (ri is Fault fault)
                    {
                        _ = fault;
                    }

                    var unitValue = Unit.Value;
                    Result<int>? maybe = Result<int>.Ok(1);
                    var unwrapped = maybe.Value;
                    var propName = nameof(Result<int>.Value);
                    var boxValue = new CustomBox(7).Value;

                    _ = (a, b, c, e, s1, s2, unitValue, unwrapped, propName, boxValue);
                    return s3;
                }
            }
            """;

        await AnalyzerTestHarness.AssertNoDiagnosticsAsync(source);
    }

    [Fact]
    public async Task NoDiagnosticsWhenBetterErrorsIsNotReferenced()
    {
        const string source = """
            public readonly record struct Result(int Value);

            public static class Sample
            {
                static Result Get() => default;

                public static int Run()
                {
                    Get();
                    Result r = default;
                    return r.Value;
                }
            }
            """;

        await AnalyzerTestHarness.AssertNoDiagnosticsAsync(source, includeBetterErrors: false);
    }
}
