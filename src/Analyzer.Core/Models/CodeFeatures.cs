namespace Analyzer.Core.Models;

public class CodeFeatures
{
    public int CyclomaticComplexity { get; init; }
    public int LinesOfCode { get; init; }
    public int NumberOfParameters { get; init; }
    public int NestingDepth { get; init; }
    public int NumberOfDependencies { get; init; }
    public bool HasAsyncMethod { get; init; }
    public bool HasTryCatch { get; init; }
    public bool HasLoop { get; init; }
    public bool HasRecursion { get; init; }
    public int NumberOfLocalVariables { get; init; }
    public int NumberOfBranches { get; init; }
    public int NumberOfReturns { get; init; }
    public float CommentDensity { get; init; }
    public int FanIn { get; init; }
    public int FanOut { get; init; }
    public bool HasPublicApi { get; init; }
    public int NumberOfAttributes { get; init; }
    public bool HasInterfaceImplementation { get; init; }
    public bool HasInheritance { get; init; }
    public int NumberOfTypeParameters { get; init; }
    public bool HasUnsafeCode { get; init; }
    public int NumberOfAllocations { get; init; }
    public bool HasLinqUsage { get; init; }
    public bool HasLockStatement { get; init; }
    public int NumberOfAsyncCalls { get; init; }
    public bool HasConfigureAwait { get; init; }
    public int LongestIdentifierLength { get; init; }
    public float AverageIdentifierLength { get; init; }
    public bool HasMagicNumbers { get; init; }
    public int NumberOfStringConcatenations { get; init; }
}