using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Analyzer.Roslyn.Performance;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class ClosureAllocationAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        "CQA106",
        "Lambda closure allocation",
        "Lambda expression captures local variables, causing allocation",
        "Performance",
        DiagnosticSeverity.Info,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeLambda, SyntaxKind.SimpleLambdaExpression);
        context.RegisterSyntaxNodeAction(AnalyzeLambda, SyntaxKind.ParenthesizedLambdaExpression);
    }

    private void AnalyzeLambda(SyntaxNodeAnalysisContext context)
    {
        var lambda = (LambdaExpressionSyntax)context.Node;

        if (CapturesLocalVariables(lambda, context.SemanticModel))
        {
            var diagnostic = Diagnostic.Create(Rule, lambda.GetLocation());
            context.ReportDiagnostic(diagnostic);
        }
    }

    private bool CapturesLocalVariables(LambdaExpressionSyntax lambda, SemanticModel semanticModel)
    {
        var containingMethod = lambda.Ancestors().OfType<MethodDeclarationSyntax>().FirstOrDefault();
        if (containingMethod == null)
            return false;

        var localVariables = containingMethod.DescendantNodes()
            .OfType<LocalDeclarationStatementSyntax>()
            .SelectMany(lds => lds.Declaration.Variables)
            .Select(v => semanticModel.GetDeclaredSymbol(v))
            .Where(s => s != null)
            .ToHashSet(SymbolEqualityComparer.Default);

        var referencedSymbols = lambda.DescendantNodes()
            .OfType<IdentifierNameSyntax>()
            .Select(i => semanticModel.GetSymbolInfo(i).Symbol)
            .Where(s => s != null)
            .ToHashSet(SymbolEqualityComparer.Default);

        return localVariables.Overlaps(referencedSymbols);
    }
}