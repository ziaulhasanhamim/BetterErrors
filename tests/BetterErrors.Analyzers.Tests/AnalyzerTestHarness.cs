using System.Collections.Immutable;
using BetterErrors.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Xunit;

namespace BetterErrors.Analyzers.Tests;

internal static class AnalyzerTestHarness
{
    private static readonly Lazy<ImmutableArray<MetadataReference>> ReferencesWithBetterErrors = new(() =>
        BuildReferences(includeBetterErrors: true));

    private static readonly Lazy<ImmutableArray<MetadataReference>> ReferencesWithoutBetterErrors = new(() =>
        BuildReferences(includeBetterErrors: false));

    private static ImmutableArray<MetadataReference> BuildReferences(bool includeBetterErrors)
    {
        var tpa = (string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")
            ?? throw new InvalidOperationException("TRUSTED_PLATFORM_ASSEMBLIES is unavailable.");

        var paths = new HashSet<string>(
            tpa.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries),
            StringComparer.OrdinalIgnoreCase);

        var betterErrorsPath = typeof(Result).Assembly.Location;
        if (includeBetterErrors)
        {
            paths.Add(betterErrorsPath);
        }
        else
        {
            paths.Remove(betterErrorsPath);
        }

        return paths
            .Select(static path => (MetadataReference)MetadataReference.CreateFromFile(path))
            .ToImmutableArray();
    }

    public static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(
        string source,
        bool includeBetterErrors = true)
    {
        var parseOptions = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Preview);
        var syntaxTree = CSharpSyntaxTree.ParseText(source, parseOptions, path: "Test.cs");

        var references = includeBetterErrors
            ? ReferencesWithBetterErrors.Value
            : ReferencesWithoutBetterErrors.Value;

        var compilationOptions = new CSharpCompilationOptions(
            OutputKind.DynamicallyLinkedLibrary,
            nullableContextOptions: NullableContextOptions.Enable);

        var compilation = CSharpCompilation.Create(
            assemblyName: "BetterErrors.AnalyzerTestCompilation",
            syntaxTrees: [syntaxTree],
            references: references,
            options: compilationOptions);

        var compilerErrors = compilation.GetDiagnostics()
            .Where(static d => d.Severity == DiagnosticSeverity.Error)
            .ToArray();

        Assert.True(
            compilerErrors.Length == 0,
            $"Test snippet failed to compile:{Environment.NewLine}{string.Join(Environment.NewLine, compilerErrors.Select(static d => d.ToString()))}");

        var withAnalyzers = compilation.WithAnalyzers(
            ImmutableArray.Create<DiagnosticAnalyzer>(new ResultUsageAnalyzer()));

        var diagnostics = await withAnalyzers.GetAnalyzerDiagnosticsAsync();
        return diagnostics
            .OrderBy(static d => d.Location.SourceSpan.Start)
            .ThenBy(static d => d.Id, StringComparer.Ordinal)
            .ToImmutableArray();
    }

    public static async Task AssertNoDiagnosticsAsync(string source, bool includeBetterErrors = true)
    {
        var diagnostics = await AnalyzeAsync(source, includeBetterErrors);
        Assert.True(
            diagnostics.IsEmpty,
            $"Expected no analyzer diagnostics, but got:{Environment.NewLine}{FormatDiagnostics(diagnostics)}");
    }

    public static void AssertDiagnostic(
        Diagnostic diagnostic,
        string expectedId,
        int expectedLine,
        string expectedSpanText,
        string? expectedMessageContains = null)
    {
        Assert.Equal(expectedId, diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);

        var lineSpan = diagnostic.Location.GetLineSpan();
        Assert.Equal(expectedLine, lineSpan.StartLinePosition.Line + 1);

        var sourceText = diagnostic.Location.SourceTree!.GetText();
        var actualText = sourceText.ToString(diagnostic.Location.SourceSpan);
        Assert.Equal(expectedSpanText, actualText);

        if (expectedMessageContains is not null)
        {
            Assert.Contains(expectedMessageContains, diagnostic.GetMessage(), StringComparison.Ordinal);
        }
    }

    private static string FormatDiagnostics(ImmutableArray<Diagnostic> diagnostics) =>
        string.Join(
            Environment.NewLine,
            diagnostics.Select(static d =>
            {
                var line = d.Location.GetLineSpan().StartLinePosition.Line + 1;
                var col = d.Location.GetLineSpan().StartLinePosition.Character + 1;
                return $"{d.Id} ({line},{col}): {d.GetMessage()}";
            }));
}
