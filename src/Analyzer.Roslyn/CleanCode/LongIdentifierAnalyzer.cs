using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Collections.Immutable;

namespace Analyzer.Roslyn.CleanCode;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class LongIdentifierAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        "CQA502",
        "Identifier name too long",
        "Identifier '{0}' has {1} characters, consider shorter name",
        "CleanCode",
        DiagnosticSeverity.Info,
        isEnabledByDefault: true);

    private const int MaxIdentifierLength = 40;

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeMethod, SyntaxKind.MethodDeclaration);
        context.RegisterSyntaxNodeAction(AnalyzeClass, SyntaxKind.ClassDeclaration);
        context.RegisterSyntaxNodeAction(AnalyzeVariable, SyntaxKind.VariableDeclarator);
    }

    private void AnalyzeMethod(SyntaxNodeAnalysisContext context)
    {
        var method = (MethodDeclarationSyntax)context.Node;
        CheckIdentifierLength(context, method.Identifier);
    }

    private void AnalyzeClass(SyntaxNodeAnalysisContext context)
    {
        var classDecl = (ClassDeclarationSyntax)context.Node;
        CheckIdentifierLength(context, classDecl.Identifier);
    }

    private void AnalyzeVariable(SyntaxNodeAnalysisContext context)
    {
        var variable = (VariableDeclaratorSyntax)context.Node;
        CheckIdentifierLength(context, variable.Identifier);
    }

    private void CheckIdentifierLength(SyntaxNodeAnalysisContext context, SyntaxToken identifier)
    {
        var length = identifier.Text.Length;
        if (length > MaxIdentifierLength)
        {
            var diagnostic = Diagnostic.Create(
                Rule,
                identifier.GetLocation(),
                identifier.Text,
                length);

            context.ReportDiagnostic(diagnostic);
        }
    }
}