using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Collections.Immutable;
using Analyzer.Core.Utilities;

namespace Analyzer.Roslyn.Maintainability;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class LargeClassAnalyzer : DiagnosticAnalyzer
{
    private const int ClassLineThreshold = 300;

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(DiagnosticDescriptors.LargeClass);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeClass, SyntaxKind.ClassDeclaration);
    }

    private void AnalyzeClass(SyntaxNodeAnalysisContext context)
    {
        var classDeclaration = (ClassDeclarationSyntax)context.Node;
        var lineCount = CalculateClassLineCount(classDeclaration);

        if (lineCount > ClassLineThreshold)
        {
            var diagnostic = Diagnostic.Create(
                DiagnosticDescriptors.LargeClass,
                classDeclaration.Identifier.GetLocation(),
                classDeclaration.Identifier.Text,
                lineCount,
                ClassLineThreshold);

            context.ReportDiagnostic(diagnostic);
        }
    }

    private int CalculateClassLineCount(ClassDeclarationSyntax classDecl)
    {
        var span = classDecl.Span;
        var text = classDecl.SyntaxTree.GetText();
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