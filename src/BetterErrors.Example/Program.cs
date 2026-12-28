using System.Runtime.CompilerServices;
using BetterErrors;

// 1. C# 15 native union pattern matching (exhaustive, zero boxing)
var fileResult = ReadConfig("missing-config.json");
var summary = fileResult switch
{
    string content => $"Loaded {content.Length} bytes",
    ConfigNotFoundError notFound => $"[{notFound.Code}] Missing '{notFound.Path}' (HTTP {notFound.ToHttpStatusCode()})",
    Fault fault => $"[{fault.Code}] {fault.Message}",
};
Console.WriteLine(summary);

// 2. Chaining with Ensure, Map, Bind, and Recover
var portResult = ParsePort("70000")
    .Ensure(p => p is >= 1 and <= 65535, Fault.Validation("port", "Port must be between 1 and 65535."))
    .Recover(_ => 8080);
Console.WriteLine($"Effective port: {portResult.GetValue()}");

// 3. Zero-boxing typed Result<T, TError> with a value-type error enum
var divideResult = Divide(10, 0);
var divideMessage = divideResult switch
{
    int quotient => $"Result: {quotient}",
    MathError.DivideByZero => "Cannot divide by zero",
    MathError.Overflow => "Integer overflow",
    MathError other => $"Math error: {other}",
};
Console.WriteLine(divideMessage);

// 4. Combining multiple results into an AggregateError (Message never throws)
var combined = Result.Combine(
    Fault.Validation("name", "Name is required."),
    Fault.NotFoundFor("Role", "admin"),
    Result.Success);

if (combined.TryGetError(out var combinedError))
{
    Console.WriteLine($"Combined ({combinedError.Category}): {combinedError.Message}");
    Console.WriteLine($"Contains NotFoundError: {combinedError.Is<NotFoundError>()}");
}

// 5. Measured struct sizes on this runtime
Console.WriteLine($"sizeof Result = {Unsafe.SizeOf<Result>()} B");
Console.WriteLine($"sizeof Result<int> = {Unsafe.SizeOf<Result<int>>()} B");
Console.WriteLine($"sizeof Result<long> = {Unsafe.SizeOf<Result<long>>()} B");
Console.WriteLine($"sizeof Result<string> = {Unsafe.SizeOf<Result<string>>()} B");
Console.WriteLine($"sizeof Result<Guid> = {Unsafe.SizeOf<Result<Guid>>()} B");
Console.WriteLine($"sizeof Result<int, MathError> = {Unsafe.SizeOf<Result<int, MathError>>()} B");

static Result<string> ReadConfig(string path) =>
    File.Exists(path)
        ? File.ReadAllText(path)
        : new ConfigNotFoundError(path).WithHelp("Create the config file or pass --config <path>.");

static Result<int> ParsePort(string raw) =>
    int.TryParse(raw, out var port)
        ? port
        : Fault.Validation("port", $"'{raw}' is not a valid integer.");

static Result<int, MathError> Divide(int a, int b)
{
    if (b == 0)
    {
        return MathError.DivideByZero;
    }

    if (a == int.MinValue && b == -1)
    {
        return MathError.Overflow;
    }

    return a / b;
}

public enum MathError : byte
{
    DivideByZero,
    Overflow,
}

public sealed record ConfigNotFoundError(string Path)
    : Fault($"Configuration file '{Path}' was not found.", ErrorCode.From("Config.NotFound"))
{
    public override ErrorCategory Category => ErrorCategory.NotFound;
}
