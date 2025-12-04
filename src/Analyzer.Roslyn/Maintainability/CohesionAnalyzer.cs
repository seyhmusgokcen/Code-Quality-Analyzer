using System.Collections.Immutable;
using System.Linq;
using Analyzer.Core.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Analyzer.Roslyn.Maintainability;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class CohesionAnalyzer : DiagnosticAnalyzer
{
    private const double CohesionThreshold = 0.3;

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.LowCohesion);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeClass, SyntaxKind.ClassDeclaration);
    }

    private void AnalyzeClass(SyntaxNodeAnalysisContext context)
    {
        var classDeclaration = (ClassDeclarationSyntax)context.Node;
        var cohesion = CalculateLackOfCohesion(classDeclaration, context.SemanticModel);

        if (cohesion < CohesionThreshold)
        {
            var diagnostic = Diagnostic.Create(
                DiagnosticDescriptors.LowCohesion,
                classDeclaration.Identifier.GetLocation(),
                classDeclaration.Identifier.Text);

            context.ReportDiagnostic(diagnostic);
        }
    }

    private double CalculateLackOfCohesion(ClassDeclarationSyntax classDecl, SemanticModel semanticModel)
    {
        var fields = classDecl.Members.OfType<FieldDeclarationSyntax>()
            .SelectMany(f => f.Declaration.Variables.Select(v => v.Identifier.Text))
            .ToList();

        var methods = classDecl.Members.OfType<MethodDeclarationSyntax>().ToList();

        if (fields.Count == 0 || methods.Count == 0)
            return 1.0;

        int totalFieldAccessCount = 0;
        foreach (var method in methods)
        {
            var identifiers = method.DescendantNodes()
                .OfType<IdentifierNameSyntax>()
                .Select(i => i.Identifier.Text);

            totalFieldAccessCount += identifiers.Count(id => fields.Contains(id));
        }

        double maxPossibleAccess = fields.Count * methods.Count;
        return maxPossibleAccess > 0 ? totalFieldAccessCount / maxPossibleAccess : 0;
    }
}