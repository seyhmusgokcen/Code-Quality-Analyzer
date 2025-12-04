using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Collections.Immutable;
using System.Text.RegularExpressions;

namespace Analyzer.Roslyn.CleanCode;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class CommentedCodeAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        "CQA503",
        "Commented-out code detected",
        "Remove commented-out code, use version control instead",
        "CleanCode",
        DiagnosticSeverity.Info,
        isEnabledByDefault: true);

    private static readonly Regex CodePattern = new(
        @"(var\s+|if\s*\(|for\s*\(|while\s*\(|return\s+|new\s+|\w+\s*=\s*)",
        RegexOptions.Compiled);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxTreeAction(AnalyzeSyntaxTree);
    }

    private void AnalyzeSyntaxTree(SyntaxTreeAnalysisContext context)
    {
        var root = context.Tree.GetRoot(context.CancellationToken);
        var triviaList = root.DescendantTrivia();

        foreach (var trivia in triviaList)
        {
            if (trivia.IsKind(SyntaxKind.SingleLineCommentTrivia) ||
                trivia.IsKind(SyntaxKind.MultiLineCommentTrivia))
            {
                var commentText = trivia.ToString();
                if (LooksLikeCode(commentText))
                {
                    var diagnostic = Diagnostic.Create(
                        Rule,
                        trivia.GetLocation());

                    context.ReportDiagnostic(diagnostic);
                }
            }
        }
    }

    private bool LooksLikeCode(string comment)
    {
        // Remove comment markers
        var cleaned = comment.Replace("//", "").Replace("/*", "").Replace("*/", "").Trim();

        // Check if it matches code patterns
        return CodePattern.IsMatch(cleaned) && cleaned.Contains(";");
    }
}