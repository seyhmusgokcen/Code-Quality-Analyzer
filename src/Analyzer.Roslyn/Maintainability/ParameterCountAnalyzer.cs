using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Collections.Immutable;
using Analyzer.Core.Utilities;

namespace Analyzer.Roslyn.Maintainability;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class ParameterCountAnalyzer : DiagnosticAnalyzer
{
    private const int MethodParameterThreshold = 5;
    private const int ConstructorParameterThreshold = 7;

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(DiagnosticDescriptors.TooManyParameters, DiagnosticDescriptors.LongParameterList);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeMethod, SyntaxKind.MethodDeclaration);
        context.RegisterSyntaxNodeAction(AnalyzeConstructor, SyntaxKind.ConstructorDeclaration);
    }

    private void AnalyzeMethod(SyntaxNodeAnalysisContext context)
    {
        var methodDeclaration = (MethodDeclarationSyntax)context.Node;
        var parameterCount = methodDeclaration.ParameterList.Parameters.Count;

        if (parameterCount > MethodParameterThreshold)
        {
            var diagnostic = Diagnostic.Create(
                DiagnosticDescriptors.TooManyParameters,
                methodDeclaration.Identifier.GetLocation(),
                methodDeclaration.Identifier.Text,
                parameterCount,
                MethodParameterThreshold);

            context.ReportDiagnostic(diagnostic);
        }
    }

    private void AnalyzeConstructor(SyntaxNodeAnalysisContext context)
    {
        var constructorDeclaration = (ConstructorDeclarationSyntax)context.Node;
        var parameterCount = constructorDeclaration.ParameterList.Parameters.Count;

        if (parameterCount > ConstructorParameterThreshold)
        {
            var className = constructorDeclaration.Identifier.Text;
            var diagnostic = Diagnostic.Create(
                DiagnosticDescriptors.LongParameterList,
                constructorDeclaration.Identifier.GetLocation(),
                className,
                parameterCount);

            context.ReportDiagnostic(diagnostic);
        }
    }
}