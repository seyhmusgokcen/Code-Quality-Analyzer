using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Analyzer.Roslyn.Architecture;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class LayerViolationAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        "CQA401",
        "Architectural layer violation",
        "Type '{0}' in layer '{1}' should not depend on '{2}' in layer '{3}'",
        "Architecture",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly Dictionary<string, int> LayerHierarchy = new()
    {
        { "Presentation", 4 },
        { "Application", 3 },
        { "Domain", 2 },
        { "Infrastructure", 1 }
    };

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(AnalyzeNamedType, SymbolKind.NamedType);
    }

    private void AnalyzeNamedType(SymbolAnalysisContext context)
    {
        var namedType = (INamedTypeSymbol)context.Symbol;
        var currentLayer = DetermineLayer(namedType.ContainingNamespace.ToDisplayString());

        if (currentLayer == null)
            return;

        foreach (var member in namedType.GetMembers())
        {
            CheckMemberDependencies(context, member, currentLayer, namedType);
        }
    }

    private void CheckMemberDependencies(SymbolAnalysisContext context, ISymbol member, string currentLayer, INamedTypeSymbol containingType)
    {
        ITypeSymbol? dependencyType = null;

        if (member is IFieldSymbol field)
            dependencyType = field.Type;
        else if (member is IPropertySymbol property)
            dependencyType = property.Type;
        else if (member is IMethodSymbol method)
            dependencyType = method.ReturnType;

        if (dependencyType != null)
        {
            var dependencyLayer = DetermineLayer(dependencyType.ContainingNamespace.ToDisplayString());
            if (dependencyLayer != null && ViolatesLayerRule(currentLayer, dependencyLayer))
            {
                var diagnostic = Diagnostic.Create(
                    Rule,
                    member.Locations.FirstOrDefault() ?? Location.None,
                    containingType.Name,
                    currentLayer,
                    dependencyType.Name,
                    dependencyLayer);

                context.ReportDiagnostic(diagnostic);
            }
        }
    }

    private string? DetermineLayer(string namespaceName)
    {
        foreach (var layer in LayerHierarchy.Keys)
        {
            if (namespaceName.Contains(layer, StringComparison.OrdinalIgnoreCase))
                return layer;
        }
        return null;
    }

    private bool ViolatesLayerRule(string fromLayer, string toLayer)
    {
        if (!LayerHierarchy.ContainsKey(fromLayer) || !LayerHierarchy.ContainsKey(toLayer))
            return false;

        // Higher layers can depend on lower layers only
        return LayerHierarchy[fromLayer] < LayerHierarchy[toLayer];
    }
}