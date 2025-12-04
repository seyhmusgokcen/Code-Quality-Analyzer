using System.Collections.Immutable;
using System.Linq;
using Analyzer.Core.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Analyzer.Roslyn.Maintainability;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class ComplexityAnalyzer : DiagnosticAnalyzer
{
    private const int ComplexityThreshold = 10;

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(DiagnosticDescriptors.ComplexMethod);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeMethod, SyntaxKind.MethodDeclaration);
    }

    private void AnalyzeMethod(SyntaxNodeAnalysisContext context)
    {
        var methodDeclaration = (MethodDeclarationSyntax)context.Node;
        var complexity = CalculateCyclomaticComplexity(methodDeclaration);

        if (complexity > ComplexityThreshold)
        {
            var diagnostic = Diagnostic.Create(
                DiagnosticDescriptors.ComplexMethod,
                methodDeclaration.Identifier.GetLocation(),
                methodDeclaration.Identifier.Text,
                complexity,
                ComplexityThreshold);

            context.ReportDiagnostic(diagnostic);
        }
    }

    private int CalculateCyclomaticComplexity(MethodDeclarationSyntax method)
    {
        int complexity = 1; // Base complexity

        var descendants = method.DescendantNodes();

        // Count decision points
        complexity += descendants.OfType<IfStatementSyntax>().Count();
        complexity += descendants.OfType<WhileStatementSyntax>().Count();
        complexity += descendants.OfType<ForStatementSyntax>().Count();
        complexity += descendants.OfType<ForEachStatementSyntax>().Count();
        complexity += descendants.OfType<CaseSwitchLabelSyntax>().Count();
        complexity += descendants.OfType<CasePatternSwitchLabelSyntax>().Count();
        complexity += descendants.OfType<CatchClauseSyntax>().Count();
        complexity += descendants.OfType<ConditionalExpressionSyntax>().Count();
        // complexity += descendants.OfType<CoalesceExpressionSyntax>().Count();

        // Count logical operators
        complexity += descendants.OfType<BinaryExpressionSyntax>()
            .Count(be => be.IsKind(SyntaxKind.LogicalAndExpression) ||
                         be.IsKind(SyntaxKind.LogicalOrExpression));

        return complexity;
    }
}