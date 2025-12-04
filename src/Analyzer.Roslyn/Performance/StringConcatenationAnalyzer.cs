using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Collections.Immutable;
using Analyzer.Core.Utilities;

namespace Analyzer.Roslyn.Performance;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class StringConcatenationAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(DiagnosticDescriptors.StringConcatenationInLoop);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeAddExpression, SyntaxKind.AddExpression);
        context.RegisterSyntaxNodeAction(AnalyzeAddAssignment, SyntaxKind.AddAssignmentExpression);
    }

    private void AnalyzeAddExpression(SyntaxNodeAnalysisContext context)
    {
        var addExpression = (BinaryExpressionSyntax)context.Node;

        if (!IsStringConcatenation(addExpression, context.SemanticModel))
            return;

        if (IsInsideLoop(addExpression))
        {
            var diagnostic = Diagnostic.Create(
                DiagnosticDescriptors.StringConcatenationInLoop,
                addExpression.GetLocation());

            context.ReportDiagnostic(diagnostic);
        }
    }

    private void AnalyzeAddAssignment(SyntaxNodeAnalysisContext context)
    {
        var assignment = (AssignmentExpressionSyntax)context.Node;

        if (!IsStringConcatenation(assignment, context.SemanticModel))
            return;

        if (IsInsideLoop(assignment))
        {
            var diagnostic = Diagnostic.Create(
                DiagnosticDescriptors.StringConcatenationInLoop,
                assignment.GetLocation());

            context.ReportDiagnostic(diagnostic);
        }
    }

    private bool IsStringConcatenation(ExpressionSyntax expression, SemanticModel semanticModel)
    {
        var typeInfo = semanticModel.GetTypeInfo(expression);
        return typeInfo.Type?.SpecialType == SpecialType.System_String;
    }

    private bool IsInsideLoop(SyntaxNode node)
    {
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
        return false;
    }
}