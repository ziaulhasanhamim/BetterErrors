using Microsoft.CodeAnalysis;

namespace BetterErrors.Analyzers;

internal static class DiagnosticDescriptors
{
    private const string UsageCategory = "Usage";
    private const string PerformanceCategory = "Performance";

    public static readonly DiagnosticDescriptor IgnoredResult = new(
        id: "BE0001",
        title: "Result return value is ignored",
        messageFormat: "The returned '{0}' value is ignored. Handle success and failure or explicitly discard it with '_ = ...'.",
        category: UsageCategory,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Ignoring a Result, Result<T>, or Result<T, TError> return value silently drops failures.");

    public static readonly DiagnosticDescriptor UninitializedDefaultResult = new(
        id: "BE0003",
        title: "Avoid uninitialized default Result",
        messageFormat: "'{0}' creates an uninitialized '{1}' (IsUninitialized == true). Use a success or failure factory method instead.",
        category: UsageCategory,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Using default for Result, Result<T>, or Result<T, TError> produces an uninitialized value that represents neither success nor failure.");

    public static readonly DiagnosticDescriptor DirectValueAccess = new(
        id: "BE0007",
        title: "Avoid accessing Result.Value directly",
        messageFormat: "Accessing '{0}.Value' may box because it is the IUnion fallback. {1}.",
        category: PerformanceCategory,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Result.Value, Result<T>.Value, and Result<T, TError>.Value exist to satisfy C# 15 IUnion and may box value types.");
}
