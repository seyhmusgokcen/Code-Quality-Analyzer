using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Analyzer.ML.FeatureExtraction;

public class FeatureWalker : CSharpSyntaxWalker
{
    private readonly SemanticModel _semanticModel;

    public int CyclomaticComplexity { get; private set; } = 1;
    public int ParameterCount { get; private set; }
    public HashSet<ITypeSymbol> Dependencies { get; } = new(SymbolEqualityComparer.Default);
    public bool HasAsync { get; private set; }
    public bool HasTryCatch { get; private set; }
    public bool HasLoop { get; private set; }
    public bool HasRecursion { get; private set; }
    public int LocalVariableCount { get; private set; }
    public int BranchCount { get; private set; }
    public int ReturnCount { get; private set; }
    public int FanIn { get; private set; }
    public int FanOut { get; private set; }
    public bool HasPublicMembers { get; private set; }
    public int AttributeCount { get; private set; }
    public bool ImplementsInterface { get; private set; }
    public bool HasBaseClass { get; private set; }
    public int TypeParameterCount { get; private set; }
    public bool HasUnsafe { get; private set; }
    public int AllocationCount { get; private set; }
    public bool HasLinq { get; private set; }
    public bool HasLock { get; private set; }
    public int AsyncCallCount { get; private set; }
    public bool HasConfigureAwait { get; private set; }
    public int LongestIdentifier { get; private set; }
    public float AverageIdentifierLength { get; private set; }
    public bool HasMagicNumbers { get; private set; }
    public int StringConcatCount { get; private set; }

    private readonly List<int> _identifierLengths = new();
    private IMethodSymbol? _currentMethod;

    public FeatureWalker(SemanticModel semanticModel) : base(SyntaxWalkerDepth.Node)
    {
        _semanticModel = semanticModel;
    }

    public override void VisitMethodDeclaration(MethodDeclarationSyntax node)
    {
        _currentMethod = _semanticModel.GetDeclaredSymbol(node);

        ParameterCount += node.ParameterList.Parameters.Count;
        TypeParameterCount += node.TypeParameterList?.Parameters.Count ?? 0;

        if (node.Modifiers.Any(SyntaxKind.AsyncKeyword))
            HasAsync = true;

        if (node.Modifiers.Any(SyntaxKind.PublicKeyword))
            HasPublicMembers = true;

        AttributeCount += node.AttributeLists.Sum(al => al.Attributes.Count);

        base.VisitMethodDeclaration(node);
        _currentMethod = null;
    }

    public override void VisitClassDeclaration(ClassDeclarationSyntax node)
    {
        var classSymbol = _semanticModel.GetDeclaredSymbol(node);
        if (classSymbol != null)
        {
            ImplementsInterface = classSymbol.AllInterfaces.Length > 0;
            HasBaseClass = classSymbol.BaseType != null &&
                          classSymbol.BaseType.SpecialType != SpecialType.System_Object;
        }

        TypeParameterCount += node.TypeParameterList?.Parameters.Count ?? 0;
        base.VisitClassDeclaration(node);
    }

    public override void VisitIfStatement(IfStatementSyntax node)
    {
        CyclomaticComplexity++;
        BranchCount++;
        base.VisitIfStatement(node);
    }

    public override void VisitWhileStatement(WhileStatementSyntax node)
    {
        CyclomaticComplexity++;
        HasLoop = true;
        base.VisitWhileStatement(node);
    }

    public override void VisitForStatement(ForStatementSyntax node)
    {
        CyclomaticComplexity++;
        HasLoop = true;
        base.VisitForStatement(node);
    }

    public override void VisitForEachStatement(ForEachStatementSyntax node)
    {
        CyclomaticComplexity++;
        HasLoop = true;
        base.VisitForEachStatement(node);
    }

    public override void VisitSwitchSection(SwitchSectionSyntax node)
    {
        CyclomaticComplexity++;
        BranchCount++;
        base.VisitSwitchSection(node);
    }

    public override void VisitCatchClause(CatchClauseSyntax node)
    {
        CyclomaticComplexity++;
        HasTryCatch = true;
        base.VisitCatchClause(node);
    }

    public override void VisitConditionalExpression(ConditionalExpressionSyntax node)
    {
        CyclomaticComplexity++;
        BranchCount++;
        base.VisitConditionalExpression(node);
    }

    public override void VisitBinaryExpression(BinaryExpressionSyntax node)
    {
        if (node.IsKind(SyntaxKind.LogicalAndExpression) ||
            node.IsKind(SyntaxKind.LogicalOrExpression))
        {
            CyclomaticComplexity++;
        }

        if (node.IsKind(SyntaxKind.AddExpression))
        {
            var leftType = _semanticModel.GetTypeInfo(node.Left).Type;
            if (leftType?.SpecialType == SpecialType.System_String)
            {
                StringConcatCount++;
            }
        }

        base.VisitBinaryExpression(node);
    }

    public override void VisitReturnStatement(ReturnStatementSyntax node)
    {
        ReturnCount++;
        base.VisitReturnStatement(node);
    }

    public override void VisitLocalDeclarationStatement(LocalDeclarationStatementSyntax node)
    {
        LocalVariableCount += node.Declaration.Variables.Count;
        base.VisitLocalDeclarationStatement(node);
    }

    public override void VisitObjectCreationExpression(ObjectCreationExpressionSyntax node)
    {
        AllocationCount++;
        var typeInfo = _semanticModel.GetTypeInfo(node);
        if (typeInfo.Type != null)
        {
            Dependencies.Add(typeInfo.Type);
        }
        base.VisitObjectCreationExpression(node);
    }

    public override void VisitInvocationExpression(InvocationExpressionSyntax node)
    {
        var symbolInfo = _semanticModel.GetSymbolInfo(node);
        if (symbolInfo.Symbol is IMethodSymbol methodSymbol)
        {
            // Check for LINQ
            if (methodSymbol.ContainingNamespace?.ToString() == "System.Linq")
            {
                HasLinq = true;
            }

            // Check for async calls
            if (methodSymbol.IsAsync || methodSymbol.ReturnType?.Name == "Task")
            {
                AsyncCallCount++;
            }

            // Check for ConfigureAwait
            if (methodSymbol.Name == "ConfigureAwait")
            {
                HasConfigureAwait = true;
            }

            // Check for recursion
            if (_currentMethod != null &&
                SymbolEqualityComparer.Default.Equals(methodSymbol, _currentMethod))
            {
                HasRecursion = true;
            }

            // Track dependencies
            if (methodSymbol.ContainingType != null)
            {
                Dependencies.Add(methodSymbol.ContainingType);
            }
        }

        base.VisitInvocationExpression(node);
    }

    public override void VisitLockStatement(LockStatementSyntax node)
    {
        HasLock = true;
        base.VisitLockStatement(node);
    }

    public override void VisitUnsafeStatement(UnsafeStatementSyntax node)
    {
        HasUnsafe = true;
        base.VisitUnsafeStatement(node);
    }

    public override void VisitIdentifierName(IdentifierNameSyntax node)
    {
        var length = node.Identifier.Text.Length;
        _identifierLengths.Add(length);
        LongestIdentifier = Math.Max(LongestIdentifier, length);
        base.VisitIdentifierName(node);
    }

    public override void VisitLiteralExpression(LiteralExpressionSyntax node)
    {
        if (node.IsKind(SyntaxKind.NumericLiteralExpression))
        {
            if (node.Token.Value is int intValue &&
                intValue != 0 && intValue != 1 && intValue != -1)
            {
                HasMagicNumbers = true;
            }
        }
        base.VisitLiteralExpression(node);
    }

    public void FinalizeCalculations()
    {
        if (_identifierLengths.Count > 0)
        {
            AverageIdentifierLength = (float)_identifierLengths.Average();
        }

        FanOut = Dependencies.Count;
        FanIn = 1; // Simplified - would need cross-file analysis
    }
}