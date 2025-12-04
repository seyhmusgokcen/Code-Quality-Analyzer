using System;
using System.Linq;
using Analyzer.Core.Interfaces;
using Analyzer.Core.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Analyzer.ML.FeatureExtraction;

public class AstFeatureExtractor
{
    public CodeFeatures ExtractFeatures(SyntaxNode node, SemanticModel semanticModel)
    {
        var walker = new FeatureWalker(semanticModel);
        walker.Visit(node);

        return new CodeFeatures
        {
            CyclomaticComplexity = walker.CyclomaticComplexity,
            LinesOfCode = CalculateLines(node),
            NumberOfParameters = walker.ParameterCount,
            NestingDepth = CalculateMaxNestingDepth(node),
            NumberOfDependencies = walker.Dependencies.Count,
            HasAsyncMethod = walker.HasAsync,
            HasTryCatch = walker.HasTryCatch,
            HasLoop = walker.HasLoop,
            HasRecursion = walker.HasRecursion,
            NumberOfLocalVariables = walker.LocalVariableCount,
            NumberOfBranches = walker.BranchCount,
            NumberOfReturns = walker.ReturnCount,
            CommentDensity = CalculateCommentDensity(node),
            FanIn = walker.FanIn,
            FanOut = walker.FanOut,
            HasPublicApi = walker.HasPublicMembers,
            NumberOfAttributes = walker.AttributeCount,
            HasInterfaceImplementation = walker.ImplementsInterface,
            HasInheritance = walker.HasBaseClass,
            NumberOfTypeParameters = walker.TypeParameterCount,
            HasUnsafeCode = walker.HasUnsafe,
            NumberOfAllocations = walker.AllocationCount,
            HasLinqUsage = walker.HasLinq,
            HasLockStatement = walker.HasLock,
            NumberOfAsyncCalls = walker.AsyncCallCount,
            HasConfigureAwait = walker.HasConfigureAwait,
            LongestIdentifierLength = walker.LongestIdentifier,
            AverageIdentifierLength = walker.AverageIdentifierLength,
            HasMagicNumbers = walker.HasMagicNumbers,
            NumberOfStringConcatenations = walker.StringConcatCount
        };
    }

    private int CalculateLines(SyntaxNode node)
    {
        var span = node.Span;
        var text = node.SyntaxTree.GetText();
        var startLine = text.Lines.GetLineFromPosition(span.Start).LineNumber;
        var endLine = text.Lines.GetLineFromPosition(span.End).LineNumber;
        return endLine - startLine + 1;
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
            || node is SwitchStatementSyntax;
    }

    private float CalculateCommentDensity(SyntaxNode node)
    {
        var totalLines = CalculateLines(node);
        if (totalLines == 0) return 0;

        var commentLines = node.DescendantTrivia()
                               .Count(t => t.IsKind(SyntaxKind.SingleLineCommentTrivia) || t.IsKind(SyntaxKind.MultiLineCommentTrivia));

        return (float)commentLines / totalLines;
    }
}