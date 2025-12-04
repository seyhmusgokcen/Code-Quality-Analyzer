using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Analyzer.Core.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Analyzer.Roslyn.Performance;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class MultipleEnumerationAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(DiagnosticDescriptors.UnnecessaryEnumeration);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeMethod, SyntaxKind.MethodDeclaration);
    }

    private void AnalyzeMethod(SyntaxNodeAnalysisContext context)
    {
        var methodDeclaration = (MethodDeclarationSyntax)context.Node;
        var enumerableUsages = new Dictionary<ISymbol, List<SyntaxNode>>(SymbolEqualityComparer.Default);

        // Find all local variables of IEnumerable type
        foreach (var localDecl in methodDeclaration.DescendantNodes().OfType<LocalDeclarationStatementSyntax>())
        {
            foreach (var variable in localDecl.Declaration.Variables)
            {
                var symbol = context.SemanticModel.GetDeclaredSymbol(variable);
                if (symbol != null && IsEnumerableType(symbol.GetType(), context.SemanticModel))
                {
                    enumerableUsages[symbol] = new List<SyntaxNode>();
                }
            }
        }

        // Track usages
        foreach (var identifier in methodDeclaration.DescendantNodes().OfType<IdentifierNameSyntax>())
        {
            var symbolInfo = context.SemanticModel.GetSymbolInfo(identifier);
            if (symbolInfo.Symbol != null && enumerableUsages.ContainsKey(symbolInfo.Symbol))
            {
                if (IsEnumeratingUsage(identifier))
                {
                    enumerableUsages[symbolInfo.Symbol].Add(identifier);
                }
            }
        }

        // Report issues for multiple enumerations
        foreach (var kvp in enumerableUsages.Where(kvp => kvp.Value.Count > 1))
        {
            var diagnostic = Diagnostic.Create(
                DiagnosticDescriptors.UnnecessaryEnumeration,
                kvp.Value[0].GetLocation());

            context.ReportDiagnostic(diagnostic);
        }
    }

    private bool IsEnumerableType(Type type, SemanticModel semanticModel)
    {
        return type.Name.Contains("IEnumerable");
    }

    private bool IsEnumeratingUsage(IdentifierNameSyntax identifier)
    {
        var parent = identifier.Parent;

        // Check for foreach
        if (parent is ForEachStatementSyntax)
            return true;

        // Check for LINQ methods
        if (parent is MemberAccessExpressionSyntax memberAccess &&
            memberAccess.Expression == identifier)
        {
            var methodName = memberAccess.Name.Identifier.Text;
            return methodName == "ToList" || methodName == "ToArray" ||
                   methodName == "Count" || methodName == "Any" ||
                   methodName == "First" || methodName == "Last";
        }

        return false;
    }
}