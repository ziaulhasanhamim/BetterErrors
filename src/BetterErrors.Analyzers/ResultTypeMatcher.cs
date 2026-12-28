using Microsoft.CodeAnalysis;

namespace BetterErrors.Analyzers;

internal sealed class ResultTypeMatcher
{
    private readonly INamedTypeSymbol? _result;
    private readonly INamedTypeSymbol? _resultOfT;
    private readonly INamedTypeSymbol? _resultOfTAndTError;

    private ResultTypeMatcher(
        INamedTypeSymbol? result,
        INamedTypeSymbol? resultOfT,
        INamedTypeSymbol? resultOfTAndTError)
    {
        _result = result;
        _resultOfT = resultOfT;
        _resultOfTAndTError = resultOfTAndTError;
    }

    public bool HasAnyResultType =>
        _result is not null || _resultOfT is not null || _resultOfTAndTError is not null;

    public static ResultTypeMatcher Create(Compilation compilation) => new(
        compilation.GetTypeByMetadataName("BetterErrors.Result"),
        compilation.GetTypeByMetadataName("BetterErrors.Result`1"),
        compilation.GetTypeByMetadataName("BetterErrors.Result`2"));

    public bool IsResultType(ITypeSymbol? type)
    {
        if (type is not INamedTypeSymbol named)
        {
            return false;
        }

        var original = named.OriginalDefinition;
        return (_result is not null && SymbolEqualityComparer.Default.Equals(original, _result))
            || (_resultOfT is not null && SymbolEqualityComparer.Default.Equals(original, _resultOfT))
            || (_resultOfTAndTError is not null && SymbolEqualityComparer.Default.Equals(original, _resultOfTAndTError));
    }

    public bool IsNonGenericResult(ITypeSymbol? type) =>
        _result is not null
        && type is INamedTypeSymbol named
        && SymbolEqualityComparer.Default.Equals(named.OriginalDefinition, _result);
}
