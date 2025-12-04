using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Collections.Immutable;

namespace Analyzer.Roslyn.AsyncConcurrency;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class FireAndForgetAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        "CQA304",
        "Unawaited async call",
        "Async method call is not awaited, exceptions will be silently ignored",
        "AsyncConcurrency",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
    }

    private void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;
        var symbolInfo = context.SemanticModel.GetSymbolInfo(invocation);

        if (symbolInfo.Symbol is not IMethodSymbol methodSymbol)
            return;

        if (!methodSymbol.IsAsync && methodSymbol.ReturnType?.Name != "Task")
            return;

        // Check if the result is awaited or assigned
        if (!IsAwaited(invocation) && !IsAssigned(invocation))
        {
            var diagnostic = Diagnostic.Create(Rule, invocation.GetLocation());
            context.ReportDiagnostic(diagnostic);
        }
    }

    private bool IsAwaited(InvocationExpressionSyntax invocation)
    {
        return invocation.Parent is AwaitExpressionSyntax;
    }

    private bool IsAssigned(InvocationExpressionSyntax invocation)
    {
        return invocation.Parent is AssignmentExpressionSyntax ||
               invocation.Parent is EqualsValueClauseSyntax ||
               invocation.Parent is ReturnStatementSyntax;
    }
}