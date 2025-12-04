using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Analyzer.Roslyn.CleanCode;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class BooleanNamingAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        "CQA504",
        "Boolean identifier naming convention",
        "Boolean '{0}' should start with 'is', 'has', 'can', or 'should'",
        "CleanCode",
        DiagnosticSeverity.Info,
        isEnabledByDefault: true);

    private static readonly HashSet<string> ValidPrefixes = new()
    {
        "is", "has", "can", "should", "are", "was", "were", "will"
    };

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeProperty, SyntaxKind.PropertyDeclaration);
        context.RegisterSyntaxNodeAction(AnalyzeField, SyntaxKind.FieldDeclaration);
        context.RegisterSyntaxNodeAction(AnalyzeMethod, SyntaxKind.MethodDeclaration);
    }

    private void AnalyzeProperty(SyntaxNodeAnalysisContext context)
    {
        var property = (PropertyDeclarationSyntax)context.Node;
        var typeInfo = context.SemanticModel.GetTypeInfo(property.Type);

        if (typeInfo.Type?.SpecialType == SpecialType.System_Boolean)
        {
            CheckBooleanNaming(context, property.Identifier);
        }
    }

    private void AnalyzeField(SyntaxNodeAnalysisContext context)
    {
        var field = (FieldDeclarationSyntax)context.Node;
        var typeInfo = context.SemanticModel.GetTypeInfo(field.Declaration.Type);

        if (typeInfo.Type?.SpecialType == SpecialType.System_Boolean)
        {
            foreach (var variable in field.Declaration.Variables)
            {
                CheckBooleanNaming(context, variable.Identifier);
            }
        }
    }

    private void AnalyzeMethod(SyntaxNodeAnalysisContext context)
    {
        var method = (MethodDeclarationSyntax)context.Node;
        var typeInfo = context.SemanticModel.GetTypeInfo(method.ReturnType);

        if (typeInfo.Type?.SpecialType == SpecialType.System_Boolean)
        {
            CheckBooleanNaming(context, method.Identifier);
        }
    }

    private void CheckBooleanNaming(SyntaxNodeAnalysisContext context, SyntaxToken identifier)
    {
        var name = identifier.Text.ToLowerInvariant();
        var startsWithPrefix = ValidPrefixes.Any(prefix => name.StartsWith(prefix));

        if (!startsWithPrefix)
        {
            var diagnostic = Diagnostic.Create(
                Rule,
                identifier.GetLocation(),
                identifier.Text);

            context.ReportDiagnostic(diagnostic);
        }
    }
}