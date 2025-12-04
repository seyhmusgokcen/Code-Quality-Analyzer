using Analyzer.Core.Interfaces;
using Analyzer.Core.Models;
using Microsoft.ML;
using Microsoft.ML.Data;

namespace Analyzer.ML.Training;

public class HotPathRiskData : CodeFeatures
{
    [LoadColumn(30)]
    public bool IsHotPath { get; set; }
}