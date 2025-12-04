namespace Analyzer.Core.Utilities;

using Microsoft.CodeAnalysis;

public static class DiagnosticDescriptors
{
    private const string Category = "CodeQuality";

    // Maintainability
    public static readonly DiagnosticDescriptor ComplexMethod = new(
        "CQA001",
        "Method has excessive cyclomatic complexity",
        "Method '{0}' has cyclomatic complexity of {1}, which exceeds the threshold of {2}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor LongMethod = new(
        "CQA002",
        "Method is too long",
        "Method '{0}' has {1} lines, which exceeds the threshold of {2}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor TooManyParameters = new(
        "CQA003",
        "Method has too many parameters",
        "Method '{0}' has {1} parameters, which exceeds the threshold of {2}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor DeepNesting = new(
        "CQA004",
        "Code has excessive nesting depth",
        "Block has nesting depth of {0}, which exceeds the threshold of {1}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor LargeClass = new(
        "CQA005",
        "Class is too large",
        "Class '{0}' has {1} lines, which exceeds the threshold of {2}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor GodClass = new(
        "CQA006",
        "Class has too many responsibilities",
        "Class '{0}' has {1} methods, which suggests it has too many responsibilities",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor LowCohesion = new(
        "CQA007",
        "Class has low cohesion",
        "Class '{0}' has low cohesion - fields are accessed by few methods",
        Category,
        DiagnosticSeverity.Info,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor HighCoupling = new(
        "CQA008",
        "Class has high coupling",
        "Class '{0}' depends on {1} other types, which exceeds the threshold of {2}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor DuplicatedCode = new(
        "CQA009",
        "Duplicated code detected",
        "Code block appears to be duplicated across multiple locations",
        Category,
        DiagnosticSeverity.Info,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor LongParameterList = new(
        "CQA010",
        "Constructor has too many parameters",
        "Constructor of '{0}' has {1} parameters, consider using builder or parameter object pattern",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    // Performance
    public static readonly DiagnosticDescriptor BoxingAllocation = new(
        "CQA101",
        "Boxing allocation detected",
        "Value type '{0}' is being boxed, causing heap allocation",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor StringConcatenationInLoop = new(
        "CQA102",
        "String concatenation in loop",
        "String concatenation inside loop should use StringBuilder",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor LinqInHotPath = new(
        "CQA103",
        "LINQ usage in hot path",
        "LINQ query in performance-critical code path may cause allocations",
        Category,
        DiagnosticSeverity.Info,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor UnnecessaryEnumeration = new(
        "CQA104",
        "Multiple enumerations of IEnumerable",
        "Collection is enumerated multiple times, consider caching with ToList() or ToArray()",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    // Security
    public static readonly DiagnosticDescriptor SqlInjection = new(
        "CQA201",
        "Potential SQL injection vulnerability",
        "SQL query uses string concatenation with user input, use parameterized queries",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor WeakCryptography = new(
        "CQA202",
        "Weak cryptographic algorithm",
        "Usage of weak cryptographic algorithm '{0}', use stronger alternatives",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor HardcodedCredentials = new(
        "CQA203",
        "Hardcoded credentials detected",
        "Hardcoded password or secret detected, use secure credential storage",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);
}