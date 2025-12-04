using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Analyzer.Core.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Analyzer.Roslyn.Maintainability;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class CouplingAnalyzer : DiagnosticAnalyzer
{
    private const int CouplingThreshold = 10;

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(DiagnosticDescriptors.HighCoupling);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeClass, SyntaxKind.ClassDeclaration);
    }

    private void AnalyzeClass(SyntaxNodeAnalysisContext context)
    {
        var classDeclaration = (ClassDeclarationSyntax)context.Node;
        var dependencies = CalculateDependencies(classDeclaration, context.SemanticModel);

        if (dependencies > CouplingThreshold)
        {
            var diagnostic = Diagnostic.Create(
                DiagnosticDescriptors.HighCoupling,
                classDeclaration.Identifier.GetLocation(),
                classDeclaration.Identifier.Text,
                dependencies,
                CouplingThreshold);

            context.ReportDiagnostic(diagnostic);
        }
    }

    private int CalculateDependencies(ClassDeclarationSyntax classDecl, SemanticModel semanticModel)
    {
        var referencedTypes = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        var classSymbol = semanticModel.GetDeclaredSymbol(classDecl);

        if (classSymbol == null)
            return 0;

        // Analyze fields
        foreach (var field in classDecl.Members.OfType<FieldDeclarationSyntax>())
        {
            var typeInfo = semanticModel.GetTypeInfo(field.Declaration.Type);
            if (typeInfo.Type is INamedTypeSymbol namedType && !namedType.Equals(classSymbol, SymbolEqualityComparer.Default))
            {
                referencedTypes.Add(namedType);
            }
        }

        // Analyze method parameters and return types
        foreach (var method in classDecl.Members.OfType<MethodDeclarationSyntax>())
        {
            var returnTypeInfo = semanticModel.GetTypeInfo(method.ReturnType);
            if (returnTypeInfo.Type is INamedTypeSymbol returnType && !returnType.Equals(classSymbol, SymbolEqualityComparer.Default))
            {
                referencedTypes.Add(returnType);
            }

            foreach (var parameter in method.ParameterList.Parameters)
            {
                if (parameter.Type != null)
                {
                    var paramTypeInfo = semanticModel.GetTypeInfo(parameter.Type);
                    if (paramTypeInfo.Type is INamedTypeSymbol paramType && !paramType.Equals(classSymbol, SymbolEqualityComparer.Default))
                    {
                        referencedTypes.Add(paramType);
                    }
                }
            }
        }

        return referencedTypes.Count;
    }
}