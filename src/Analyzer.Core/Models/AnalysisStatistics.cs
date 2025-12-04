using System;
using System.Collections.Generic;
using Analyzer.Core.Enums;

namespace Analyzer.Core.Models;

public sealed class AnalysisStatistics
{
    public int TotalIssues { get; init; }
    public Dictionary<IssueSeverity, int> IssuesBySeverity { get; init; } = new();
    public Dictionary<IssueCategory, int> IssuesByCategory { get; init; } = new();
    public int FilesAnalyzed { get; init; }
    public int LinesOfCode { get; init; }
    public int MlPredictionsExecuted { get; init; }
    public int EmbeddingSearchesExecuted { get; init; }
    public int LlmCallsExecuted { get; init; }
}