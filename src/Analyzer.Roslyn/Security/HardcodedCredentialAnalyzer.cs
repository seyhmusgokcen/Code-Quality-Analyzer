using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.RegularExpressions;
using Analyzer.Core.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Analyzer.Roslyn.Security;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class HardcodedCredentialAnalyzer : DiagnosticAnalyzer
{
    private static readonly HashSet<string> SensitiveVariableNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "password", "passwd", "pwd", "secret", "apikey", "api_key",
        "token", "credential", "connectionstring", "connstr"
    };

    private static readonly Regex PasswordPattern = new(@"(password|passwd|pwd|secret|apikey|token)\s*=\s*[""'][^""']+[""']", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(DiagnosticDescriptors.HardcodedCredentials);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeAssignment, SyntaxKind.SimpleAssignmentExpression);
        context.RegisterSyntaxNodeAction(AnalyzeVariableDeclaration, SyntaxKind.VariableDeclarator);
    }

    private void AnalyzeAssignment(SyntaxNodeAnalysisContext context)
    {
        var assignment = (AssignmentExpressionSyntax)context.Node;

        if (assignment.Left is IdentifierNameSyntax identifier &&
            IsSensitiveVariable(identifier.Identifier.Text) &&
            assignment.Right is LiteralExpressionSyntax literal &&
            !string.IsNullOrWhiteSpace(literal.Token.ValueText))
        {
            var diagnostic = Diagnostic.Create(
                DiagnosticDescriptors.HardcodedCredentials,
                assignment.GetLocation());

            context.ReportDiagnostic(diagnostic);
        }
    }

    private void AnalyzeVariableDeclaration(SyntaxNodeAnalysisContext context)
    {
        var declarator = (VariableDeclaratorSyntax)context.Node;

        if (IsSensitiveVariable(declarator.Identifier.Text) &&
            declarator.Initializer?.Value is LiteralExpressionSyntax literal &&
            !string.IsNullOrWhiteSpace(literal.Token.ValueText))
        {
            var diagnostic = Diagnostic.Create(
                DiagnosticDescriptors.HardcodedCredentials,
                declarator.GetLocation());

            context.ReportDiagnostic(diagnostic);
        }
    }

    private bool IsSensitiveVariable(string variableName)
    {
        return SensitiveVariableNames.Any(sensitive => variableName.Contains(sensitive, StringComparison.OrdinalIgnoreCase));
    }
}