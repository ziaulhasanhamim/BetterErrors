using System.Runtime.CompilerServices;
using BenchmarkDotNet.Attributes;
using BetterErrors;

namespace BetterErrors.Benchmarks;

[MemoryDiagnoser]
public class AsyncResultBenchmarks
{
    private int _value = 42;

    [Benchmark(Baseline = true)]
    public async ValueTask<int> ValueTask_Result_Await()
    {
        Result<int> result = await GetValueTaskAsync(_value).ConfigureAwait(false);
        return result switch
        {
            int v => v + 1,
            Fault => -1,
        };
    }

    [Benchmark]
    public async Task<int> Task_Result_Await()
    {
        Result<int> result = await GetTaskAsync(_value).ConfigureAwait(false);
        return result switch
        {
            int v => v + 1,
            Fault => -1,
        };
    }

    [Benchmark]
    public ValueTask<int> ValueTask_MatchAsync() =>
        GetValueTaskAsync(_value).MatchAsync(static v => v + 1, static _ => -1);

    [Benchmark]
    public Task<int> Task_MatchAsync() =>
        GetTaskAsync(_value).MatchAsync(static v => v + 1, static _ => -1);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ValueTask<Result<int>> GetValueTaskAsync(int value) =>
        ValueTask.FromResult(Result<int>.Ok(value));

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Task<Result<int>> GetTaskAsync(int value) =>
        Task.FromResult(Result<int>.Ok(value));
}
