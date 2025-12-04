using System.Collections.Immutable;
using System.Linq;
using Analyzer.Core.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Analyzer.Roslyn.Maintainability;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class GodClassAnalyzer : DiagnosticAnalyzer
{
    private const int MethodCountThreshold = 20;

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(DiagnosticDescriptors.GodClass);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeClass, SyntaxKind.ClassDeclaration);
    }

    private void AnalyzeClass(SyntaxNodeAnalysisContext context)
    {
        var classDeclaration = (ClassDeclarationSyntax)context.Node;
        var methodCount = classDeclaration.Members.OfType<MethodDeclarationSyntax>()
                                                  .Count(m => m.Modifiers.Any(mod => mod.IsKind(SyntaxKind.PublicKeyword) || mod.IsKind(SyntaxKind.ProtectedKeyword)));

        if (methodCount > MethodCountThreshold)
        {
            var diagnostic = Diagnostic.Create(
                DiagnosticDescriptors.GodClass,
                classDeclaration.Identifier.GetLocation(),
                classDeclaration.Identifier.Text,
                methodCount);

            context.ReportDiagnostic(diagnostic);
        }
    }
}