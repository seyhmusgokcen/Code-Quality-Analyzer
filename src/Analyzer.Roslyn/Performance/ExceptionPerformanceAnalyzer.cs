using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Analyzer.Roslyn.Performance;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class ExceptionPerformanceAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        "CQA108",
        "Exception used for control flow",
        "Throwing exceptions for control flow is expensive",
        "Performance",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeThrow, SyntaxKind.ThrowStatement);
    }

    private void AnalyzeThrow(SyntaxNodeAnalysisContext context)
    {
        var throwStatement = (ThrowStatementSyntax)context.Node;

        // Check if throw is inside normal control flow (not in catch block)
        if (!IsInCatchBlock(throwStatement) && IsInControlFlow(throwStatement))
        {
            var diagnostic = Diagnostic.Create(Rule, throwStatement.GetLocation());
            context.ReportDiagnostic(diagnostic);
        }
    }

    private bool IsInCatchBlock(SyntaxNode node)
    {
        return node.Ancestors().OfType<CatchClauseSyntax>().Any();
    }

    private bool IsInControlFlow(SyntaxNode node)
    {
        var parent = node.Parent;
        while (parent != null)
        {
            if (parent is IfStatementSyntax || parent is SwitchStatementSyntax)
                return true;
            parent = parent.Parent;
        }
        return false;
    }
}