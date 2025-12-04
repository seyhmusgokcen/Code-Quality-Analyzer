namespace Analyzer.Core.Models;

using System.Collections.Generic;

public sealed class MlPrediction
{
    public required string PredictedLabel { get; init; }
    public required float Confidence { get; init; }
    public Dictionary<string, float> Probabilities { get; init; } = new();
}