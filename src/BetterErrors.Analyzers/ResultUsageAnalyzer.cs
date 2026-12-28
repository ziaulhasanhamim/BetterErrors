using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace BetterErrors.Analyzers;

/// <summary>
/// Reports common correctness and performance mistakes when using BetterErrors result types.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ResultUsageAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        ImmutableArray.Create(
            DiagnosticDescriptors.IgnoredResult,
            DiagnosticDescriptors.UninitializedDefaultResult,
            DiagnosticDescriptors.DirectValueAccess);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(static startContext =>
        {
            var matcher = ResultTypeMatcher.Create(startContext.Compilation);
            if (!matcher.HasAnyResultType)
            {
                return;
            }

            startContext.RegisterOperationAction(
                operationContext => AnalyzeExpressionStatement(operationContext, matcher),
                OperationKind.ExpressionStatement);

            startContext.RegisterOperationAction(
                operationContext => AnalyzeDefaultValue(operationContext, matcher),
                OperationKind.DefaultValue);

            startContext.RegisterOperationAction(
                operationContext => AnalyzePropertyReference(operationContext, matcher),
                OperationKind.PropertyReference);
        });
    }

    private static void AnalyzeExpressionStatement(OperationAnalysisContext context, ResultTypeMatcher matcher)
    {
        var statement = (IExpressionStatementOperation)context.Operation;
        if (statement.IsImplicit || statement.Syntax is not ExpressionStatementSyntax)
        {
            return;
        }

        var expression = statement.Operation;
        if (expression.Kind is not (OperationKind.Invocation or OperationKind.Await or OperationKind.ObjectCreation))
        {
            return;
        }

        if (matcher.IsResultType(expression.Type))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.IgnoredResult,
                expression.Syntax.GetLocation(),
                expression.Type!.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)));
        }
    }

    private static void AnalyzeDefaultValue(OperationAnalysisContext context, ResultTypeMatcher matcher)
    {
        var defaultValue = (IDefaultValueOperation)context.Operation;
        if (defaultValue.IsImplicit || !matcher.IsResultType(defaultValue.Type))
        {
            return;
        }

        if (IsOutParameterAssignment(defaultValue))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.UninitializedDefaultResult,
            defaultValue.Syntax.GetLocation(),
            defaultValue.Syntax.ToString(),
            defaultValue.Type!.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)));
    }

    private static bool IsOutParameterAssignment(IDefaultValueOperation defaultValue)
    {
        IOperation current = defaultValue;
        while (current.Parent is IConversionOperation { IsImplicit: true } conversion)
        {
            current = conversion;
        }

        return current.Parent is ISimpleAssignmentOperation assignment
            && ReferenceEquals(assignment.Value, current)
            && assignment.Target is IParameterReferenceOperation { Parameter.RefKind: RefKind.Out };
    }

    private static void AnalyzePropertyReference(OperationAnalysisContext context, ResultTypeMatcher matcher)
    {
        var propertyRef = (IPropertyReferenceOperation)context.Operation;
        if (propertyRef.IsImplicit || propertyRef.Property.Name != "Value" || IsInsideNameOf(propertyRef))
        {
            return;
        }

        var containingType = propertyRef.Property.ContainingType;
        if (!matcher.IsResultType(containingType))
        {
            return;
        }

        var advice = matcher.IsNonGenericResult(containingType)
            ? "Use 'TryGetError(out var error)', 'IsSuccess', or C# 15 pattern matching instead"
            : "Use 'GetValue()', 'TryGetValue(out var value)', or C# 15 pattern matching instead";

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.DirectValueAccess,
            propertyRef.Syntax.GetLocation(),
            containingType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
            advice));
    }

    private static bool IsInsideNameOf(IOperation operation)
    {
        for (var current = operation.Parent; current is not null; current = current.Parent)
        {
            if (current.Kind == OperationKind.NameOf)
            {
                return true;
            }
        }

        return false;
    }
}
