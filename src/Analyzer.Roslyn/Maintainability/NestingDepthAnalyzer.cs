using System;
using System.Collections.Immutable;
using Analyzer.Core.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Analyzer.Roslyn.Maintainability;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class NestingDepthAnalyzer : DiagnosticAnalyzer
{
    private const int NestingThreshold = 4;

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(DiagnosticDescriptors.DeepNesting);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeMethod, SyntaxKind.MethodDeclaration);
    }

    private void AnalyzeMethod(SyntaxNodeAnalysisContext context)
    {
        var methodDeclaration = (MethodDeclarationSyntax)context.Node;
        var maxDepth = CalculateMaxNestingDepth(methodDeclaration);

        if (maxDepth > NestingThreshold)
        {
            var diagnostic = Diagnostic.Create(
                DiagnosticDescriptors.DeepNesting,
                methodDeclaration.Identifier.GetLocation(),
                maxDepth,
                NestingThreshold);

            context.ReportDiagnostic(diagnostic);
        }
    }

    private int CalculateMaxNestingDepth(SyntaxNode node)
    {
        int maxDepth = 0;
        CalculateDepthRecursive(node, 0, ref maxDepth);
        return maxDepth;
    }

    private void CalculateDepthRecursive(SyntaxNode node, int currentDepth, ref int maxDepth)
    {
        if (IsNestingNode(node))
        {
            currentDepth++;
            maxDepth = Math.Max(maxDepth, currentDepth);
        }

        foreach (var child in node.ChildNodes())
        {
            CalculateDepthRecursive(child, currentDepth, ref maxDepth);
        }
    }

    private bool IsNestingNode(SyntaxNode node)
    {
        return node is IfStatementSyntax
            || node is ForStatementSyntax
            || node is ForEachStatementSyntax
            || node is WhileStatementSyntax
            || node is DoStatementSyntax
            || node is SwitchStatementSyntax
            || node is TryStatementSyntax
            || node is LockStatementSyntax;
    }
}