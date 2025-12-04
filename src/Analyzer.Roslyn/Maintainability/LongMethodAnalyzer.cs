using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using System.Collections.Immutable;
using Analyzer.Core.Utilities;

namespace Analyzer.Roslyn.Maintainability;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class LongMethodAnalyzer : DiagnosticAnalyzer
{
    private const int LineThreshold = 50;

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(DiagnosticDescriptors.LongMethod);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeMethod, SyntaxKind.MethodDeclaration);
    }

    private void AnalyzeMethod(SyntaxNodeAnalysisContext context)
    {
        var methodDeclaration = (MethodDeclarationSyntax)context.Node;

        if (methodDeclaration.Body == null && methodDeclaration.ExpressionBody == null)
            return;

        var lineCount = CalculateLineCount(methodDeclaration, context.SemanticModel);

        if (lineCount > LineThreshold)
        {
            var diagnostic = Diagnostic.Create(
                DiagnosticDescriptors.LongMethod,
                methodDeclaration.Identifier.GetLocation(),
                methodDeclaration.Identifier.Text,
                lineCount,
                LineThreshold);

            context.ReportDiagnostic(diagnostic);
        }
    }

    private int CalculateLineCount(MethodDeclarationSyntax method, SemanticModel semanticModel)
    {
        var span = method.Span;
        var text = method.SyntaxTree.GetText();
        var startLine = text.Lines.GetLineFromPosition(span.Start).LineNumber;
        var endLine = text.Lines.GetLineFromPosition(span.End).LineNumber;

        int nonEmptyLines = 0;
        for (int i = startLine; i <= endLine; i++)
        {
            var line = text.Lines[i].ToString().Trim();
            if (!string.IsNullOrWhiteSpace(line) && !line.StartsWith("//"))
                nonEmptyLines++;
        }

        return nonEmptyLines;
    }
}