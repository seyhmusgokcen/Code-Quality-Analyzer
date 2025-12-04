using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Collections.Immutable;

namespace Analyzer.Roslyn.Architecture;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class DependencyInversionAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        "CQA402",
        "Violation of dependency inversion principle",
        "High-level class '{0}' depends on low-level concrete class '{1}', use abstraction instead",
        "Architecture",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeConstructor, SyntaxKind.ConstructorDeclaration);
    }

    private void AnalyzeConstructor(SyntaxNodeAnalysisContext context)
    {
        var constructor = (ConstructorDeclarationSyntax)context.Node;
        var classSymbol = context.SemanticModel.GetDeclaredSymbol(constructor)?.ContainingType;

        if (classSymbol == null || !IsHighLevelClass(classSymbol))
            return;

        foreach (var parameter in constructor.ParameterList.Parameters)
        {
            if (parameter.Type == null)
                continue;

            var typeInfo = context.SemanticModel.GetTypeInfo(parameter.Type);
            if (typeInfo.Type is INamedTypeSymbol parameterType)
            {
                if (IsConcreteClass(parameterType) && IsLowLevelClass(parameterType))
                {
                    var diagnostic = Diagnostic.Create(
                        Rule,
                        parameter.GetLocation(),
                        classSymbol.Name,
                        parameterType.Name);

                    context.ReportDiagnostic(diagnostic);
                }
            }
        }
    }

    private bool IsHighLevelClass(INamedTypeSymbol type)
    {
        var namespaceName = type.ContainingNamespace.ToDisplayString();
        return namespaceName.Contains("Application") ||
               namespaceName.Contains("Domain") ||
               namespaceName.Contains("Service");
    }

    private bool IsLowLevelClass(INamedTypeSymbol type)
    {
        var namespaceName = type.ContainingNamespace.ToDisplayString();
        return namespaceName.Contains("Infrastructure") ||
               namespaceName.Contains("Data") ||
               namespaceName.Contains("Repository");
    }

    private bool IsConcreteClass(INamedTypeSymbol type)
    {
        return type.TypeKind == TypeKind.Class &&
               !type.IsAbstract &&
               type.TypeKind != TypeKind.Interface;
    }
}