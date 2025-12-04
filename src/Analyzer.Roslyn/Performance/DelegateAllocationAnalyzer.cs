using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Collections.Immutable;

namespace Analyzer.Roslyn.Performance;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class DelegateAllocationAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        "CQA107",
        "Delegate allocation in hot path",
        "Delegate is allocated in performance-critical code",
        "Performance",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeArgument, SyntaxKind.Argument);
    }

    private void AnalyzeArgument(SyntaxNodeAnalysisContext context)
    {
        var argument = (ArgumentSyntax)context.Node;

        if (argument.Expression is not (IdentifierNameSyntax or MemberAccessExpressionSyntax))
            return;

        var typeInfo = context.SemanticModel.GetTypeInfo(argument.Expression);
        if (typeInfo.Type?.TypeKind != TypeKind.Delegate)
            return;

        if (IsInHotPath(argument))
        {
            var diagnostic = Diagnostic.Create(Rule, argument.GetLocation());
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
}