using System.Collections.Generic;
using Analyzer.Core.Enums;
using Microsoft.CodeAnalysis;

namespace Analyzer.Core.Models;

public sealed class AnalysisIssue
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required IssueSeverity Severity { get; init; }
    public required IssueCategory Category { get; init; }
    public required Location Location { get; init; }
    public string? Suggestion { get; init; }
    public Dictionary<string, object> Metadata { get; init; } = new();
    public double? ConfidenceScore { get; init; }
    public string? MlPrediction { get; init; }
    public List<SimilarIssueReference> SimilarIssues { get; init; } = new();
    public string? LLMSuggestion { get; set; }
}