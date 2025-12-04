using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Analyzer.Core.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Analyzer.Roslyn.Performance;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class LinqPerformanceAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.LinqInHotPath);

    private static readonly HashSet<string> LinqMethods = new()
    {
        "Where", "Select", "SelectMany", "OrderBy", "OrderByDescending",
        "GroupBy", "Join", "GroupJoin", "Aggregate", "Any", "All",
        "Contains", "Count", "Sum", "Average", "Min", "Max", "First",
        "FirstOrDefault", "Last", "LastOrDefault", "Single", "SingleOrDefault"
    };

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
        context.RegisterSyntaxNodeAction(AnalyzeQueryExpression, SyntaxKind.QueryExpression);
    }

    private void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;

        if (!IsLinqMethod(invocation, context.SemanticModel))
            return;

        if (IsInHotPath(invocation))
        {
            var diagnostic = Diagnostic.Create(
                DiagnosticDescriptors.LinqInHotPath,
                invocation.GetLocation());

            context.ReportDiagnostic(diagnostic);
        }
    }

    private void AnalyzeQueryExpression(SyntaxNodeAnalysisContext context)
    {
        var queryExpression = (QueryExpressionSyntax)context.Node;

        if (IsInHotPath(queryExpression))
        {
            var diagnostic = Diagnostic.Create(
                DiagnosticDescriptors.LinqInHotPath,
                queryExpression.GetLocation());

            context.ReportDiagnostic(diagnostic);
        }
    }

    private bool IsLinqMethod(InvocationExpressionSyntax invocation, SemanticModel semanticModel)
    {
        if (invocation.Expression is MemberAccessExpressionSyntax memberAccess)
        {
            var methodName = memberAccess.Name.Identifier.Text;
            if (!LinqMethods.Contains(methodName))
                return false;

            var symbolInfo = semanticModel.GetSymbolInfo(invocation);
            if (symbolInfo.Symbol is IMethodSymbol methodSymbol)
            {
                return methodSymbol.ContainingNamespace?.ToString() == "System.Linq";
            }
        }
        return false;
    }

    private bool IsInHotPath(SyntaxNode node)
    {
        // Check if inside a loop
        var current = node.Parent;
        while (current != null)
        {
            if (current is ForStatementSyntax ||
                current is ForEachStatementSyntax ||
                current is WhileStatementSyntax ||
                current is DoStatementSyntax)
            {
                return true;
            }
            current = current.Parent;
        }

        // Check if in method with "hot path" indicators
        var containingMethod = node.Ancestors().OfType<MethodDeclarationSyntax>().FirstOrDefault();
        if (containingMethod != null)
        {
            var methodName = containingMethod.Identifier.Text.ToLowerInvariant();
            if (methodName.Contains("process") ||
                methodName.Contains("calculate") ||
                methodName.Contains("compute") ||
                methodName.Contains("update"))
            {
                return true;
            }
        }

        return false;
    }
}