using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Analyzer.Core.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Analyzer.Roslyn.Security;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class WeakCryptographyAnalyzer : DiagnosticAnalyzer
{
    private static readonly HashSet<string> WeakAlgorithms = new()
    {
        "MD5", "SHA1", "DES", "TripleDES", "RC2"
    };

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(DiagnosticDescriptors.WeakCryptography);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeObjectCreation, SyntaxKind.ObjectCreationExpression);
        context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
    }

    private void AnalyzeObjectCreation(SyntaxNodeAnalysisContext context)
    {
        var objectCreation = (ObjectCreationExpressionSyntax)context.Node;
        var typeInfo = context.SemanticModel.GetTypeInfo(objectCreation);

        if (typeInfo.Type != null && IsWeakAlgorithm(typeInfo.Type.Name))
        {
            var diagnostic = Diagnostic.Create(
                DiagnosticDescriptors.WeakCryptography,
                objectCreation.GetLocation(),
                typeInfo.Type.Name);

            context.ReportDiagnostic(diagnostic);
        }
    }

    private void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;

        if (invocation.Expression is MemberAccessExpressionSyntax memberAccess)
        {
            var methodName = memberAccess.Name.Identifier.Text;
            if (methodName == "Create")
            {
                var symbolInfo = context.SemanticModel.GetSymbolInfo(invocation);
                if (symbolInfo.Symbol is IMethodSymbol methodSymbol)
                {
                    if (IsWeakAlgorithm(methodSymbol.ContainingType.Name))
                    {
                        var diagnostic = Diagnostic.Create(
                            DiagnosticDescriptors.WeakCryptography,
                            invocation.GetLocation(),
                            methodSymbol.ContainingType.Name);

                        context.ReportDiagnostic(diagnostic);
                    }
                }
            }
        }
    }

    private bool IsWeakAlgorithm(string typeName)
    {
        return WeakAlgorithms.Any(weak => typeName.Contains(weak));
    }
}