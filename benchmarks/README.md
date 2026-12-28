# BetterErrors Benchmarks

Real BenchmarkDotNet measurements for **BetterErrors v2.0** on .NET 11 with C# 15 discriminated unions.

## Environment

- **OS:** macOS Sequoia 15.7.4 (24G517) [Darwin 24.6.0]
- **CPU:** Apple M1, 1 CPU, 8 logical and 8 physical cores
- **Memory:** 8 GB Total
- **.NET SDK:** `11.0.100`
- **Runtime:** `.NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a`
- **BenchmarkDotNet:** `0.16.0-preview.2` (required for native `net11.0` runtime recognition; `0.15.8` throws `NotImplementedException` for `RuntimeMoniker.NotRecognized`)
- **Job:** `ShortRun (IterationCount=3, LaunchCount=1, WarmupCount=3)`

> **Note:** Running under `ShortRun` keeps iteration count low (3 measured iterations), so individual high-variance methods (notably `BoxedUnion_Ok_Switch` and `Match_Ok_CapturingLambda_NoInline`) show wide 99.9% confidence intervals and a high `StdDev`. The **Allocated** bytes and relative orders of magnitude are deterministic. Re-run without `--job short` for tighter latency CIs.

## How to Reproduce

Run from `benchmarks/BetterErrors.Benchmarks/` (BenchmarkDotNet's `CsProjCoreToolchain` locates the `.csproj` relative to the current working directory):

```bash
cd benchmarks/BetterErrors.Benchmarks

# Print struct sizes only
dotnet run -c Release -- --sizes-only

# Run all suites (short job)
dotnet run -c Release -- --job short --filter "*" --exporters github

# Run a single suite
dotnet run -c Release -- --job short --filter "*ResultPatternMatchingBenchmarks*"

# Run with default BenchmarkDotNet precision
dotnet run -c Release -- --filter "*"
```

## Struct Sizes (`Unsafe.SizeOf<T>()`)

| Type | Bytes | Notes |
| --- | ---: | --- |
| `Result` | 8 | Single `Fault?` / sentinel reference |
| `Result<int>` | 16 | `Fault?` / sentinel + `int` (padded) |
| `Result<long>` | 16 | `Fault?` / sentinel + `long` |
| `Result<string>` | 16 | `Fault?` / sentinel + `string?` |
| `Result<Guid>` | 24 | `Fault?` / sentinel + 16-byte `Guid` |
| `Result<decimal>` | 24 | `Fault?` / sentinel + 16-byte `decimal` |
| `Result<DateTimeOffset>` | 24 | `Fault?` / sentinel + 16-byte `DateTimeOffset` |
| `Result<int, MathError>` | 12 | 1-byte tag + `int` + `MathError : byte` (aligned) |
| `BoxedResult<int>` | 8 | C# 15 shorthand `union` — single `object?`, boxes `int` (24 B on heap) |
| `BoxedResult<string>` | 8 | C# 15 shorthand `union` — single `object?` |
| `BoxedResult<Guid>` | 8 | C# 15 shorthand `union` — single `object?`, boxes `Guid` on heap |
| `Unit` | 1 | Empty value type |
| `ErrorCode` | 8 | Single `string?` wrapper |

## 1. Pattern Matching: Custom `[Union]` vs C# 15 Shorthand `union`

Each benchmark calls a `[MethodImpl(MethodImplOptions.NoInlining)]` method returning the union and matches it with a C# 15 `switch` expression. Failure paths reuse a cached `Fault` instance to isolate union dispatch overhead.

| Method | Mean | Error | StdDev | Ratio | RatioSD | Gen0 | Allocated | Alloc Ratio |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `ResultOfInt_Ok_Switch` | 1.672 ns | 0.7560 ns | 0.0414 ns | 1.00 | 0.00 | - | - | NA |
| `ResultOfInt_Error_Switch` | 2.054 ns | 0.4456 ns | 0.0244 ns | 1.23 | 0.03 | - | - | NA |
| `ResultOfIntAndEnum_Ok_Switch` | 1.498 ns | 0.3205 ns | 0.0176 ns | 0.90 | 0.02 | - | - | NA |
| `ResultOfIntAndEnum_Error_Switch` | 1.521 ns | 0.4473 ns | 0.0245 ns | 0.91 | 0.02 | - | - | NA |
| `BoxedUnion_Ok_Switch` | 7.064 ns | 51.0409 ns | 2.7977 ns | 4.23 | 1.45 | 0.0038 | 24 B | NA |
| `BoxedUnion_Error_Switch` | 2.156 ns | 2.1001 ns | 0.1151 ns | 1.29 | 0.07 | - | - | NA |

**Takeaway:** The C# 15 shorthand `public union BoxedResult<T>(T, Fault);` is 8 bytes on the stack, but boxes every `int` onto the managed heap (24 B allocated, ~4.2x slower on the ok path). `Result<int>` and `Result<int, MathError>` allocate **0 B** on both ok and error paths.

## 2. Failure Path: `Result<int>` vs `throw`/`catch`

| Method | Mean | Error | StdDev | Ratio | RatioSD | Gen0 | Allocated | Alloc Ratio |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `Result_Failure_CachedFault` | 2.035 ns | 0.2766 ns | 0.0152 ns | 1.00 | 0.00 | - | - | NA |
| `Result_Failure_FreshFault` | 22.372 ns | 19.7544 ns | 1.0828 ns | 10.99 | 0.47 | 0.0242 | 152 B | NA |
| `Exception_ThrowCatch` | 1,025.230 ns | 133.5679 ns | 7.3213 ns | 503.85 | 4.49 | 0.0467 | 296 B | NA |

**Takeaway:** On the failure path, returning `Result<int>` is **~46x faster** with a freshly allocated `Fault` (22.4 ns / 152 B vs 1,025.2 ns / 296 B) and **~504x faster** with a cached `Fault` (2.0 ns / 0 B).

## 3. Functional Composition: Stateless `TState` vs Capturing Lambda

| Method | Mean | Error | StdDev | Median | Ratio | RatioSD | Gen0 | Allocated | Alloc Ratio |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `Match_Ok_StatelessState` | 2.046 ns | 2.1641 ns | 0.1186 ns | 1.981 ns | 1.00 | 0.00 | - | - | NA |
| `Match_Ok_CapturingLambda` | 1.924 ns | 0.7731 ns | 0.0424 ns | 1.911 ns | 0.94 | 0.05 | - | - | NA |
| `Match_Ok_StatelessState_NoInline` | 3.245 ns | 1.6837 ns | 0.0923 ns | 3.291 ns | 1.59 | 0.09 | - | - | NA |
| `Match_Ok_CapturingLambda_NoInline` | 24.376 ns | 333.1086 ns | 18.2588 ns | 13.985 ns | 11.94 | 7.77 | 0.0179 | 112 B | NA |
| `Match_Error_StatelessState` | 1.916 ns | 1.3543 ns | 0.0742 ns | 1.883 ns | 0.94 | 0.06 | - | - | NA |
| `Match_Error_CapturingLambda` | 1.545 ns | 0.1053 ns | 0.0058 ns | 1.542 ns | 0.76 | 0.04 | - | - | NA |
| `Map_Ok_StatelessState` | 1.879 ns | 0.0223 ns | 0.0012 ns | 1.879 ns | 0.92 | 0.04 | - | - | NA |
| `Map_Ok_CapturingLambda` | 1.606 ns | 0.4129 ns | 0.0226 ns | 1.598 ns | 0.79 | 0.04 | - | - | NA |
| `Map_Ok_StatelessState_NoInline` | 3.431 ns | 20.9164 ns | 1.1465 ns | 2.785 ns | 1.68 | 0.49 | - | - | NA |
| `Map_Ok_CapturingLambda_NoInline` | 11.327 ns | 12.3103 ns | 0.6748 ns | 11.099 ns | 5.55 | 0.39 | 0.0089 | 56 B | NA |

**Takeaway:** When `Match`/`Map` is fully inlined by .NET 11 RyuJIT, delegate escape analysis elides the capturing lambda allocations (`0 B`). Across a non-inlined boundary (`_NoInline`), capturing lambdas allocate **56 B per delegate** (56 B for `Map`, 112 B for `Match`), whereas the stateless `TState` overloads always allocate **0 B**.

## 4. Async Completion: `ValueTask<Result<int>>` vs `Task<Result<int>>`

Each benchmark calls a `[MethodImpl(MethodImplOptions.NoInlining)]` method that completes synchronously (`ValueTask.FromResult` vs `Task.FromResult`).

| Method | Mean | Error | StdDev | Ratio | RatioSD | Gen0 | Allocated | Alloc Ratio |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `ValueTask_Result_Await` | 12.69 ns | 48.159 ns | 2.640 ns | 1.00 | 0.00 | - | - | NA |
| `Task_Result_Await` | 27.39 ns | 17.559 ns | 0.962 ns | 2.22 | 0.37 | 0.0242 | 152 B | NA |
| `ValueTask_MatchAsync` | 11.74 ns | 2.730 ns | 0.150 ns | 0.95 | 0.16 | - | - | NA |
| `Task_MatchAsync` | 34.26 ns | 50.404 ns | 2.763 ns | 2.77 | 0.50 | 0.0242 | 152 B | NA |

**Takeaway:** For synchronously completing async paths (cache hits, fast validation), `ValueTask<Result<int>>` allocates **0 B** and runs **2.2x–2.9x faster** than `Task<Result<int>>` (152 B allocated per call).
