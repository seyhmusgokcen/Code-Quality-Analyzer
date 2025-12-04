using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Analyzer.Roslyn.Testability;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class SealedClassAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        "CQA601",
        "Class should be sealed or virtual",
        "Class '{0}' is neither sealed nor has virtual members, making it hard to test",
        "Testability",
        DiagnosticSeverity.Info,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeClass, SyntaxKind.ClassDeclaration);
    }

    private void AnalyzeClass(SyntaxNodeAnalysisContext context)
    {
        var classDecl = (ClassDeclarationSyntax)context.Node;

        if (classDecl.Modifiers.Any(SyntaxKind.SealedKeyword) ||
            classDecl.Modifiers.Any(SyntaxKind.AbstractKeyword) ||
            classDecl.Modifiers.Any(SyntaxKind.StaticKeyword))
        {
            return;
        }

        var hasVirtualMembers = classDecl.Members
            .OfType<MethodDeclarationSyntax>()
            .Any(m => m.Modifiers.Any(SyntaxKind.VirtualKeyword));

        if (!hasVirtualMembers && HasDependencies(classDecl))
        {
            var diagnostic = Diagnostic.Create(
                Rule,
                classDecl.Identifier.GetLocation(),
                classDecl.Identifier.Text);

            context.ReportDiagnostic(diagnostic);
        }
    }

    private bool HasDependencies(ClassDeclarationSyntax classDecl)
    {
        return classDecl.Members.OfType<FieldDeclarationSyntax>().Any() ||
               classDecl.Members.OfType<PropertyDeclarationSyntax>().Any();
    }
}