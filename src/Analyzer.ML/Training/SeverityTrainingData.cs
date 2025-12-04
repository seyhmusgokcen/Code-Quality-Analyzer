using Analyzer.Core.Interfaces;
using Analyzer.Core.Models;
using Microsoft.ML;
using Microsoft.ML.Data;

namespace Analyzer.ML.Training;

public class SeverityTrainingData : CodeFeatures
{
    [LoadColumn(30)]
    public string Severity { get; set; } = "";
}