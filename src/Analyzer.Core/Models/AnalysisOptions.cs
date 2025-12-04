using System.Collections.Generic;
using Analyzer.Core.Enums;

namespace Analyzer.Core.Models;

public sealed class AnalysisOptions
{
    public bool EnableMlPredictions { get; init; } = true;
    public bool EnableEmbeddingSearch { get; init; } = true;
    public bool EnableLlmSuggestions { get; init; } = false;
    public int MaxLlmCallsPerRun { get; init; } = 100;
    public HashSet<IssueCategory> EnabledCategories { get; init; } = new()
    {
        IssueCategory.Maintainability,
        IssueCategory.Performance,
        IssueCategory.Security,
        IssueCategory.AsyncConcurrency,
        IssueCategory.Architecture,
        IssueCategory.CleanCode,
        IssueCategory.Testability
    };
}