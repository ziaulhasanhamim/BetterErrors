using System.Runtime.CompilerServices;
using BenchmarkDotNet.Running;
using BetterErrors;
using BetterErrors.Benchmarks;

PrintStructSizes();

if (args.Contains("--sizes-only", StringComparer.OrdinalIgnoreCase))
{
    return;
}

BenchmarkSwitcher
    .FromAssembly(typeof(Program).Assembly)
    .Run(args);

static void PrintStructSizes()
{
    Console.WriteLine("=== Struct Sizes (Unsafe.SizeOf<T>()) ===");
    Console.WriteLine($"  {"Type",-28} {"Bytes",5}");
    Console.WriteLine($"  {new string('-', 28)} {new string('-', 5)}");
    Print<Result>("Result");
    Print<Result<int>>("Result<int>");
    Print<Result<long>>("Result<long>");
    Print<Result<string>>("Result<string>");
    Print<Result<Guid>>("Result<Guid>");
    Print<Result<decimal>>("Result<decimal>");
    Print<Result<DateTimeOffset>>("Result<DateTimeOffset>");
    Print<Result<int, MathError>>("Result<int, MathError>");
    Print<BoxedResult<int>>("BoxedResult<int>");
    Print<BoxedResult<string>>("BoxedResult<string>");
    Print<BoxedResult<Guid>>("BoxedResult<Guid>");
    Print<Unit>("Unit");
    Print<ErrorCode>("ErrorCode");
    Console.WriteLine();
}

static void Print<T>(string name) =>
    Console.WriteLine($"  {name,-28} {Unsafe.SizeOf<T>(),5}");
