using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Analyzer.Roslyn.Performance;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class AllocationAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        "CQA105",
        "Excessive allocations in hot path",
        "Object allocation detected in performance-critical path",
        "Performance",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeObjectCreation, SyntaxKind.ObjectCreationExpression);
        context.RegisterSyntaxNodeAction(AnalyzeArrayCreation, SyntaxKind.ArrayCreationExpression);
    }

    private void AnalyzeObjectCreation(SyntaxNodeAnalysisContext context)
    {
        var objectCreation = (ObjectCreationExpressionSyntax)context.Node;

        if (IsInHotPath(objectCreation) && !IsPooledOrReused(objectCreation))
        {
            var diagnostic = Diagnostic.Create(Rule, objectCreation.GetLocation());
            context.ReportDiagnostic(diagnostic);
        }
    }

    private void AnalyzeArrayCreation(SyntaxNodeAnalysisContext context)
    {
        var arrayCreation = (ArrayCreationExpressionSyntax)context.Node;

        if (IsInHotPath(arrayCreation))
        {
            var diagnostic = Diagnostic.Create(Rule, arrayCreation.GetLocation());
            context.ReportDiagnostic(diagnostic);
        }
    }

    private bool IsInHotPath(SyntaxNode node)
    {
        var current = node.Parent;
        while (current != null)
        {
            if (current is ForStatementSyntax ||
                current is ForEachStatementSyntax ||
                current is WhileStatementSyntax)
            {
                return true;
            }
            current = current.Parent;
        }
        return false;
    }

    private bool IsPooledOrReused(ObjectCreationExpressionSyntax objectCreation)
    {
        // Check if assigned to a field or static variable (potential pooling)
        var assignment = objectCreation.Ancestors().OfType<AssignmentExpressionSyntax>().FirstOrDefault();

        if (assignment?.Left is MemberAccessExpressionSyntax memberAccess)
        {
            return memberAccess.Expression is ThisExpressionSyntax || memberAccess.Expression is IdentifierNameSyntax { Identifier.Text: var name } && name.Contains("Pool");
        }

        return false;
    }
}