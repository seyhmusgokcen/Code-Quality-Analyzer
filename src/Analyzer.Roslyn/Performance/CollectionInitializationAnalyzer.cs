using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Collections.Immutable;

namespace Analyzer.Roslyn.Performance;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class CollectionInitializationAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        "CQA109",
        "Collection capacity not specified",
        "Collection created without capacity, may cause multiple reallocations",
        "Performance",
        DiagnosticSeverity.Info,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeObjectCreation, SyntaxKind.ObjectCreationExpression);
    }

    private void AnalyzeObjectCreation(SyntaxNodeAnalysisContext context)
    {
        var objectCreation = (ObjectCreationExpressionSyntax)context.Node;
        var typeInfo = context.SemanticModel.GetTypeInfo(objectCreation);

        if (typeInfo.Type == null)
            return;

        var typeName = typeInfo.Type.Name;
        if (IsResizableCollection(typeName) && !HasCapacityArgument(objectCreation))
        {
            var diagnostic = Diagnostic.Create(Rule, objectCreation.GetLocation());
            context.ReportDiagnostic(diagnostic);
        }
    }

    private bool IsResizableCollection(string typeName)
    {
        return typeName == "List" ||
               typeName == "Dictionary" ||
               typeName == "HashSet" ||
               typeName == "StringBuilder";
    }

    private bool HasCapacityArgument(ObjectCreationExpressionSyntax objectCreation)
    {
        return objectCreation.ArgumentList?.Arguments.Count > 0;
    }
}