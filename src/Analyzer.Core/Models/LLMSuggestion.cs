using System.Collections.Generic;

namespace Analyzer.Core.Models;

public sealed class LLMSuggestion
{
    public required string IssueId { get; init; }
    public required string Suggestion { get; init; }
    public string? ProposedFix { get; init; }
    public string? DiffPatch { get; init; }
    public float Confidence { get; init; }
    public bool SafetyCheckPassed { get; init; }
    public List<string> Warnings { get; init; } = new();
}