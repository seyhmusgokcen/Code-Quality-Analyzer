using Analyzer.Core.Interfaces;
using Analyzer.Core.Models;
using Microsoft.ML;
using Microsoft.ML.Data;

namespace Analyzer.ML.Training;

public class TrainingResult
{
    public required ITransformer Model { get; init; }
    public double MacroAccuracy { get; init; }
    public double MicroAccuracy { get; init; }
    public double LogLoss { get; init; }
    public double LogLossReduction { get; init; }
    public double Accuracy { get; init; }
    public double Auc { get; init; }
    public double F1Score { get; init; }
}