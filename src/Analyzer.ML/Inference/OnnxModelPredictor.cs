using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Analyzer.Core.Interfaces;
using Analyzer.Core.Models;
using Microsoft.ML;
using Microsoft.ML.Data;

namespace Analyzer.ML.Inference;

public class OnnxModelPredictor : IMLPredictor
{
    private readonly MLContext _mlContext;
    private ITransformer? _severityModel;
    private ITransformer? _smellTypeModel;
    private ITransformer? _hotPathModel;
    private PredictionEngine<FeatureInput, SeverityPrediction>? _severityEngine;
    private PredictionEngine<FeatureInput, SmellTypePrediction>? _smellTypeEngine;
    private PredictionEngine<FeatureInput, HotPathPrediction>? _hotPathEngine;

    public OnnxModelPredictor()
    {
        _mlContext = new MLContext();
    }

    public void LoadModelsAsync(string severityModelPath, string smellTypeModelPath, string hotPathModelPath)
    {
        _severityModel = _mlContext.Model.Load(severityModelPath, out var severitySchema);
        _smellTypeModel = _mlContext.Model.Load(smellTypeModelPath, out var smellTypeSchema);
        _hotPathModel = _mlContext.Model.Load(hotPathModelPath, out var hotPathSchema);

        _severityEngine = _mlContext.Model.CreatePredictionEngine<FeatureInput, SeverityPrediction>(_severityModel);
        _smellTypeEngine = _mlContext.Model.CreatePredictionEngine<FeatureInput, SmellTypePrediction>(_smellTypeModel);
        _hotPathEngine = _mlContext.Model.CreatePredictionEngine<FeatureInput, HotPathPrediction>(_hotPathModel);
    }

    public Task<MlPrediction> PredictSeverityAsync(AnalysisIssue issue, CancellationToken cancellationToken = default)
    {
        if (_severityEngine == null)
            throw new InvalidOperationException("Models not loaded");

        var features = IssueToFeatures(issue);
        var prediction = _severityEngine.Predict(features);

        return Task.FromResult(new MlPrediction
        {
            PredictedLabel = prediction.PredictedLabel,
            Confidence = prediction.Score.Max(),
            Probabilities = new Dictionary<string, float>
            {
                ["Info"] = prediction.Score[0],
                ["Warning"] = prediction.Score[1],
                ["Error"] = prediction.Score[2],
                ["Critical"] = prediction.Score[3]
            }
        });
    }

    public Task<MlPrediction> PredictSmellTypeAsync(CodeFeatures features, CancellationToken cancellationToken = default)
    {
        if (_smellTypeEngine == null)
            throw new InvalidOperationException("Models not loaded");

        var input = FeaturesToInput(features);
        var prediction = _smellTypeEngine.Predict(input);

        return Task.FromResult(new MlPrediction
        {
            PredictedLabel = prediction.PredictedLabel,
            Confidence = prediction.Score.Max(),
            Probabilities = prediction.Score.Select((s, i) => new { Index = i, Score = s })
                .ToDictionary(x => $"Type{x.Index}", x => x.Score)
        });
    }

    public Task<MlPrediction> PredictHotPathRiskAsync(CodeFeatures features, CancellationToken cancellationToken = default)
    {
        if (_hotPathEngine == null)
            throw new InvalidOperationException("Models not loaded");

        var input = FeaturesToInput(features);
        var prediction = _hotPathEngine.Predict(input);

        return Task.FromResult(new MlPrediction
        {
            PredictedLabel = prediction.IsHotPath ? "HotPath" : "Normal",
            Confidence = prediction.Probability,
            Probabilities = new Dictionary<string, float>
            {
                ["HotPath"] = prediction.Probability,
                ["Normal"] = 1 - prediction.Probability
            }
        });
    }

    public Task TrainModelsAsync(string trainingDataPath, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Use ModelTrainer for training");
    }

    public Task ExportModelsAsync(string outputPath, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Use ModelTrainer for export");
    }

    private FeatureInput IssueToFeatures(AnalysisIssue issue)
    {
        // Extract features from issue metadata
        return new FeatureInput
        {
            CyclomaticComplexity = GetMetadataFloat(issue, "CyclomaticComplexity", 1),
            LinesOfCode = GetMetadataFloat(issue, "LinesOfCode", 10),
            NumberOfParameters = GetMetadataFloat(issue, "NumberOfParameters", 0),
            NestingDepth = GetMetadataFloat(issue, "NestingDepth", 1),
            NumberOfDependencies = GetMetadataFloat(issue, "NumberOfDependencies", 0)
        };
    }

    private FeatureInput FeaturesToInput(CodeFeatures features)
    {
        return new FeatureInput
        {
            CyclomaticComplexity = features.CyclomaticComplexity,
            LinesOfCode = features.LinesOfCode,
            NumberOfParameters = features.NumberOfParameters,
            NestingDepth = features.NestingDepth,
            NumberOfDependencies = features.NumberOfDependencies,
            NumberOfBranches = features.NumberOfBranches,
            NumberOfReturns = features.NumberOfReturns,
            CommentDensity = features.CommentDensity,
            FanIn = features.FanIn,
            FanOut = features.FanOut
        };
    }

    private float GetMetadataFloat(AnalysisIssue issue, string key, float defaultValue)
    {
        if (issue.Metadata.TryGetValue(key, out var value))
        {
            return Convert.ToSingle(value);
        }
        return defaultValue;
    }
}