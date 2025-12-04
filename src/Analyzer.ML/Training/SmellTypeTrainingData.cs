using Analyzer.Core.Interfaces;
using Analyzer.Core.Models;
using Microsoft.ML;
using Microsoft.ML.Data;

namespace Analyzer.ML.Training;

public class SmellTypeTrainingData : CodeFeatures
{
    [LoadColumn(30)]
    public string SmellType { get; set; } = "";
}