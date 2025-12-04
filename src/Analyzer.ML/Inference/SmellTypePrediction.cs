using System;
using Microsoft.ML.Data;

namespace Analyzer.ML.Inference;

public class SmellTypePrediction
{
    [ColumnName("PredictedLabel")]
    public string PredictedLabel { get; set; } = "";

    [ColumnName("Score")]
    public float[] Score { get; set; } = Array.Empty<float>();
}