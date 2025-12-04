using System.Collections.Immutable;
using System.Linq;
using Analyzer.Core.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Analyzer.Roslyn.Security;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class SqlInjectionAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(DiagnosticDescriptors.SqlInjection);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeStringLiteral, SyntaxKind.AddExpression);
        context.RegisterSyntaxNodeAction(AnalyzeInterpolation, SyntaxKind.InterpolatedStringExpression);
    }

    private void AnalyzeStringLiteral(SyntaxNodeAnalysisContext context)
    {
        var binaryExpression = (BinaryExpressionSyntax)context.Node;

        if (!IsSqlQuery(binaryExpression, context.SemanticModel))
            return;

        if (ContainsUserInput(binaryExpression, context.SemanticModel))
        {
            var diagnostic = Diagnostic.Create(
                DiagnosticDescriptors.SqlInjection,
                binaryExpression.GetLocation());

            context.ReportDiagnostic(diagnostic);
        }
    }

    private void AnalyzeInterpolation(SyntaxNodeAnalysisContext context)
    {
        var interpolatedString = (InterpolatedStringExpressionSyntax)context.Node;

        if (!IsSqlQuery(interpolatedString, context.SemanticModel))
            return;

        var diagnostic = Diagnostic.Create(
            DiagnosticDescriptors.SqlInjection,
            interpolatedString.GetLocation());

        context.ReportDiagnostic(diagnostic);
    }

    private bool IsSqlQuery(ExpressionSyntax expression, SemanticModel semanticModel)
    {
        var stringValue = GetStringValue(expression);
        if (string.IsNullOrEmpty(stringValue))
            return false;

        var upperValue = stringValue.ToUpperInvariant();
        return upperValue.Contains("SELECT") ||
               upperValue.Contains("INSERT") ||
               upperValue.Contains("UPDATE") ||
               upperValue.Contains("DELETE") ||
               upperValue.Contains("DROP") ||
               upperValue.Contains("CREATE TABLE");
    }

    private string? GetStringValue(ExpressionSyntax expression)
    {
        if (expression is LiteralExpressionSyntax literal)
        {
            return literal.Token.ValueText;
        }

        if (expression is BinaryExpressionSyntax binary)
        {
            var left = GetStringValue(binary.Left);
            var right = GetStringValue(binary.Right);
            return left + right;
        }

        return null;
    }

    private bool ContainsUserInput(BinaryExpressionSyntax expression, SemanticModel semanticModel)
    {
        // Check if right side contains variables, parameters, or method calls
        var rightDescendants = expression.Right.DescendantNodesAndSelf();
        return rightDescendants.OfType<IdentifierNameSyntax>().Any() ||
               rightDescendants.OfType<InvocationExpressionSyntax>().Any();
    }
}