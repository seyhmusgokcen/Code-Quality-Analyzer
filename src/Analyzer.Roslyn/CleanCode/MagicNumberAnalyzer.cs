using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Analyzer.Roslyn.CleanCode;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class MagicNumberAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        "CQA501",
        "Magic number detected",
        "Magic number '{0}' should be extracted to a named constant",
        "CleanCode",
        DiagnosticSeverity.Info,
        isEnabledByDefault: true);

    private static readonly HashSet<int> AllowedNumbers = new() { -1, 0, 1, 2 };

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeLiteral, SyntaxKind.NumericLiteralExpression);
    }

    private void AnalyzeLiteral(SyntaxNodeAnalysisContext context)
    {
        var literal = (LiteralExpressionSyntax)context.Node;

        if (literal.Token.Value is int intValue)
        {
            if (!AllowedNumbers.Contains(intValue) && !IsInAllowedContext(literal))
            {
                var diagnostic = Diagnostic.Create(
                    Rule,
                    literal.GetLocation(),
                    intValue);

                context.ReportDiagnostic(diagnostic);
            }
        }
    }

    private bool IsInAllowedContext(LiteralExpressionSyntax literal)
    {
        // Allow in const declarations
        var parent = literal.Parent;
        while (parent != null)
        {
            if (parent is VariableDeclarationSyntax varDecl &&
                varDecl.Parent is FieldDeclarationSyntax fieldDecl &&
                fieldDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.ConstKeyword)))
            {
                return true;
            }

            // Allow in array size declarations
            if (parent is ArrayRankSpecifierSyntax)
                return true;

            parent = parent.Parent;
        }

        return false;
    }
}