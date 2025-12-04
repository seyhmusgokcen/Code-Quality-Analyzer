using Microsoft.ML.Data;

namespace Analyzer.ML.Inference;

public class HotPathPrediction
{
    [ColumnName("PredictedLabel")]
    public bool IsHotPath { get; set; }

    [ColumnName("Probability")]
    public float Probability { get; set; }

    [ColumnName("Score")]
    public float Score { get; set; }
}