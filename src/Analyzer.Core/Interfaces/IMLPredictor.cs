namespace Analyzer.Core.Interfaces;

using System.Threading;
using System.Threading.Tasks;
using Models;

public interface IMLPredictor
{
    Task<MlPrediction> PredictSeverityAsync(AnalysisIssue issue, CancellationToken cancellationToken = default);
    Task<MlPrediction> PredictSmellTypeAsync(CodeFeatures features, CancellationToken cancellationToken = default);
    Task<MlPrediction> PredictHotPathRiskAsync(CodeFeatures features, CancellationToken cancellationToken = default);
    Task TrainModelsAsync(string trainingDataPath, CancellationToken cancellationToken = default);
    Task ExportModelsAsync(string outputPath, CancellationToken cancellationToken = default);
}