using System.Runtime.CompilerServices;
using BenchmarkDotNet.Attributes;
using BetterErrors;

namespace BetterErrors.Benchmarks;

[MemoryDiagnoser]
public class FunctionalCompositionBenchmarks
{
    private readonly Result<int> _ok = 21;
    private readonly Result<int> _error = Fault.NotFound("Missing item.");
    private int _multiplier = 2;
    private int _offset = 7;

    [Benchmark(Baseline = true)]
    public int Match_Ok_StatelessState() =>
        _ok.Match(
            (Multiplier: _multiplier, Offset: _offset),
            static (state, v) => (v * state.Multiplier) + state.Offset,
            static (state, _) => -state.Offset);

    [Benchmark]
    public int Match_Ok_CapturingLambda() =>
        _ok.Match(
            v => (v * _multiplier) + _offset,
            _ => -_offset);

    [Benchmark]
    public int Match_Ok_StatelessState_NoInline() =>
        MatchNoInline(
            _ok,
            (Multiplier: _multiplier, Offset: _offset),
            static (state, v) => (v * state.Multiplier) + state.Offset,
            static (state, _) => -state.Offset);

    [Benchmark]
    public int Match_Ok_CapturingLambda_NoInline() =>
        MatchNoInline(
            _ok,
            v => (v * _multiplier) + _offset,
            _ => -_offset);

    [Benchmark]
    public int Match_Error_StatelessState() =>
        _error.Match(
            (Multiplier: _multiplier, Offset: _offset),
            static (state, v) => (v * state.Multiplier) + state.Offset,
            static (state, _) => -state.Offset);

    [Benchmark]
    public int Match_Error_CapturingLambda() =>
        _error.Match(
            v => (v * _multiplier) + _offset,
            _ => -_offset);

    [Benchmark]
    public Result<int> Map_Ok_StatelessState() =>
        _ok.Map(
            (Multiplier: _multiplier, Offset: _offset),
            static (state, v) => (v * state.Multiplier) + state.Offset);

    [Benchmark]
    public Result<int> Map_Ok_CapturingLambda() =>
        _ok.Map(v => (v * _multiplier) + _offset);

    [Benchmark]
    public Result<int> Map_Ok_StatelessState_NoInline() =>
        MapNoInline(
            _ok,
            (Multiplier: _multiplier, Offset: _offset),
            static (state, v) => (v * state.Multiplier) + state.Offset);

    [Benchmark]
    public Result<int> Map_Ok_CapturingLambda_NoInline() =>
        MapNoInline(_ok, v => (v * _multiplier) + _offset);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int MatchNoInline(Result<int> result, Func<int, int> onSuccess, Func<Fault, int> onFailure) =>
        result.Match(onSuccess, onFailure);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int MatchNoInline<TState>(
        Result<int> result,
        TState state,
        Func<TState, int, int> onSuccess,
        Func<TState, Fault, int> onFailure) =>
        result.Match(state, onSuccess, onFailure);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Result<int> MapNoInline(Result<int> result, Func<int, int> mapper) =>
        result.Map(mapper);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Result<int> MapNoInline<TState>(
        Result<int> result,
        TState state,
        Func<TState, int, int> mapper) =>
        result.Map(state, mapper);
}
