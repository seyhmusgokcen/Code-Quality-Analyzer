using System.Collections.Generic;

namespace Analyzer.Core.Models;

public sealed class SimilarCodeResult
{
    public required string CodeId { get; init; }
    public required double SimilarityScore { get; init; }
    public required Dictionary<string, object> Metadata { get; init; }
    public string? Code { get; init; }
}
