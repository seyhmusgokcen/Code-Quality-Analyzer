using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Analyzer.Roslyn.Architecture;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class CircularDependencyAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        "CQA403",
        "Circular dependency detected",
        "Circular dependency between '{0}' and '{1}'",
        "Architecture",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationAction(AnalyzeCompilation);
    }

    private void AnalyzeCompilation(CompilationAnalysisContext context)
    {
        var dependencyGraph = BuildDependencyGraph(context.Compilation);
        var cycles = DetectCycles(dependencyGraph);

        foreach (var cycle in cycles)
        {
            if (cycle.Count >= 2)
            {
                var diagnostic = Diagnostic.Create(
                    Rule,
                    Location.None,
                    cycle[0].Name,
                    cycle[1].Name);

                context.ReportDiagnostic(diagnostic);
            }
        }
    }

    private Dictionary<INamedTypeSymbol, HashSet<INamedTypeSymbol>> BuildDependencyGraph(Compilation compilation)
    {
        var graph = new Dictionary<INamedTypeSymbol, HashSet<INamedTypeSymbol>>(SymbolEqualityComparer.Default);

        foreach (var syntaxTree in compilation.SyntaxTrees)
        {
            var semanticModel = compilation.GetSemanticModel(syntaxTree);
            var root = syntaxTree.GetRoot();

            foreach (var classDecl in root.DescendantNodes().OfType<Microsoft.CodeAnalysis.CSharp.Syntax.ClassDeclarationSyntax>())
            {
                var classSymbol = semanticModel.GetDeclaredSymbol(classDecl) as INamedTypeSymbol;
                if (classSymbol == null)
                    continue;

                if (!graph.ContainsKey(classSymbol))
                    graph[classSymbol] = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);

                // Analyze field dependencies
                foreach (var field in classDecl.Members.OfType<Microsoft.CodeAnalysis.CSharp.Syntax.FieldDeclarationSyntax>())
                {
                    var typeInfo = semanticModel.GetTypeInfo(field.Declaration.Type);
                    if (typeInfo.Type is INamedTypeSymbol fieldType && !fieldType.Equals(classSymbol, SymbolEqualityComparer.Default))
                    {
                        graph[classSymbol].Add(fieldType);
                    }
                }
            }
        }

        return graph;
    }

    private List<List<INamedTypeSymbol>> DetectCycles(Dictionary<INamedTypeSymbol, HashSet<INamedTypeSymbol>> graph)
    {
        var cycles = new List<List<INamedTypeSymbol>>();
        var visited = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        var recursionStack = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);

        foreach (var node in graph.Keys)
        {
            if (!visited.Contains(node))
            {
                DetectCyclesRecursive(node, graph, visited, recursionStack, new List<INamedTypeSymbol>(), cycles);
            }
        }

        return cycles;
    }

    private bool DetectCyclesRecursive(
        INamedTypeSymbol node,
        Dictionary<INamedTypeSymbol, HashSet<INamedTypeSymbol>> graph,
        HashSet<INamedTypeSymbol> visited,
        HashSet<INamedTypeSymbol> recursionStack,
        List<INamedTypeSymbol> path,
        List<List<INamedTypeSymbol>> cycles)
    {
        visited.Add(node);
        recursionStack.Add(node);
        path.Add(node);

        if (graph.ContainsKey(node))
        {
            foreach (var neighbor in graph[node])
            {
                if (!visited.Contains(neighbor))
                {
                    if (DetectCyclesRecursive(neighbor, graph, visited, recursionStack, path, cycles))
                        return true;
                }
                else if (recursionStack.Contains(neighbor))
                {
                    var cycleStart = path.IndexOf(neighbor);
                    if (cycleStart >= 0)
                    {
                        cycles.Add(path.Skip(cycleStart).ToList());
                    }
                    return true;
                }
            }
        }

        path.RemoveAt(path.Count - 1);
        recursionStack.Remove(node);
        return false;
    }
}