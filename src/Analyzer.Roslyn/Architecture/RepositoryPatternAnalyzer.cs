using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Analyzer.Roslyn.Architecture;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class RepositoryPatternAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        "CQA404",
        "Repository pattern violation",
        "Direct database access in '{0}', use repository pattern instead",
        "Architecture",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    private static readonly HashSet<string> DatabaseTypes = new()
    {
        "DbContext", "SqlConnection", "SqlCommand", "IDbConnection"
    };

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
        var classSymbol = context.SemanticModel.GetDeclaredSymbol(classDecl);

        if (classSymbol == null || IsRepositoryOrDataAccess(classSymbol))
            return;

        foreach (var field in classDecl.Members.OfType<FieldDeclarationSyntax>())
        {
            var typeInfo = context.SemanticModel.GetTypeInfo(field.Declaration.Type);
            if (typeInfo.Type != null && IsDatabaseType(typeInfo.Type))
            {
                var diagnostic = Diagnostic.Create(
                    Rule,
                    field.GetLocation(),
                    classSymbol.Name);

                context.ReportDiagnostic(diagnostic);
            }
        }
    }

    private bool IsRepositoryOrDataAccess(INamedTypeSymbol type)
    {
        return type.Name.Contains("Repository") ||
               type.Name.Contains("DataAccess") ||
               type.ContainingNamespace.ToDisplayString().Contains("Repository") ||
               type.ContainingNamespace.ToDisplayString().Contains("Data");
    }

    private bool IsDatabaseType(ITypeSymbol type)
    {
        return DatabaseTypes.Any(dbType => type.Name.Contains(dbType));
    }
}