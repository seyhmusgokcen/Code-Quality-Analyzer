using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Collections.Immutable;
using Analyzer.Core.Utilities;

namespace Analyzer.Roslyn.Performance;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class BoxingAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(DiagnosticDescriptors.BoxingAllocation);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeArgument, SyntaxKind.Argument);
        context.RegisterSyntaxNodeAction(AnalyzeInterpolation, SyntaxKind.Interpolation);
    }

    private void AnalyzeArgument(SyntaxNodeAnalysisContext context)
    {
        var argument = (ArgumentSyntax)context.Node;
        var argumentType = context.SemanticModel.GetTypeInfo(argument.Expression).Type;

        if (argumentType == null || !argumentType.IsValueType)
            return;

        var parameter = DetermineParameter(argument, context.SemanticModel);
        if (parameter == null)
            return;

        var parameterType = parameter.Type;

        // Check if value type is being passed to object or interface parameter
        if (parameterType.SpecialType == SpecialType.System_Object ||
            parameterType.TypeKind == TypeKind.Interface)
        {
            var diagnostic = Diagnostic.Create(
                DiagnosticDescriptors.BoxingAllocation,
                argument.GetLocation(),
                argumentType.Name);

            context.ReportDiagnostic(diagnostic);
        }
    }

    private void AnalyzeInterpolation(SyntaxNodeAnalysisContext context)
    {
        var interpolation = (InterpolationSyntax)context.Node;
        var expressionType = context.SemanticModel.GetTypeInfo(interpolation.Expression).Type;

        if (expressionType != null && expressionType.IsValueType)
        {
            var diagnostic = Diagnostic.Create(
                DiagnosticDescriptors.BoxingAllocation,
                interpolation.GetLocation(),
                expressionType.Name);

            context.ReportDiagnostic(diagnostic);
        }
    }

    private IParameterSymbol? DetermineParameter(ArgumentSyntax argument, SemanticModel semanticModel)
    {
        var argumentList = argument.Parent as ArgumentListSyntax;
        if (argumentList?.Parent is InvocationExpressionSyntax invocation)
        {
            var symbolInfo = semanticModel.GetSymbolInfo(invocation);
            if (symbolInfo.Symbol is IMethodSymbol methodSymbol)
            {
                int argumentIndex = argumentList.Arguments.IndexOf(argument);
                if (argumentIndex >= 0 && argumentIndex < methodSymbol.Parameters.Length)
                {
                    return methodSymbol.Parameters[argumentIndex];
                }
            }
        }
        return null;
    }
}