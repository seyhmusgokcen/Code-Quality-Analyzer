namespace Analyzer.Core.Models;

public sealed class SimilarIssueReference
{
    public required string IssueId { get; init; }
    public required double SimilarityScore { get; init; }
    public required string Description { get; init; }
}