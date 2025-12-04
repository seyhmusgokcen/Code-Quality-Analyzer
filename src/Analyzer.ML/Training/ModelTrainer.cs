using System.IO;
using System.Threading.Tasks;
using Analyzer.Core.Interfaces;
using Analyzer.Core.Models;
using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Trainers;

namespace Analyzer.ML.Training;

public class ModelTrainer
{
    private readonly MLContext _mlContext;

    public ModelTrainer()
    {
        _mlContext = new MLContext(seed: 42);
    }

    public async Task<TrainingResult> TrainSeverityPredictionModel(string trainingDataPath)
    {
        var dataView = _mlContext.Data.LoadFromTextFile<SeverityTrainingData>(
            trainingDataPath,
            hasHeader: true,
            separatorChar: ',');

        var split = _mlContext.Data.TrainTestSplit(dataView, testFraction: 0.2);

        var pipeline = _mlContext.Transforms.Conversion.MapValueToKey("Label", nameof(SeverityTrainingData.Severity))
            .Append(_mlContext.Transforms.Concatenate("Features",
                nameof(CodeFeatures.CyclomaticComplexity),
                nameof(CodeFeatures.LinesOfCode),
                nameof(CodeFeatures.NumberOfParameters),
                nameof(CodeFeatures.NestingDepth),
                nameof(CodeFeatures.NumberOfDependencies),
                nameof(CodeFeatures.NumberOfBranches),
                nameof(CodeFeatures.NumberOfReturns),
                nameof(CodeFeatures.CommentDensity),
                nameof(CodeFeatures.FanIn),
                nameof(CodeFeatures.FanOut)))
            .Append(_mlContext.Transforms.NormalizeMinMax("Features"))
            .Append(_mlContext.MulticlassClassification.Trainers.SdcaMaximumEntropy(
                labelColumnName: "Label",
                featureColumnName: "Features"))
            .Append(_mlContext.Transforms.Conversion.MapKeyToValue("PredictedLabel"));

        var model = pipeline.Fit(split.TrainSet);
        var predictions = model.Transform(split.TestSet);
        var metrics = _mlContext.MulticlassClassification.Evaluate(predictions);

        return new TrainingResult
        {
            Model = model,
            MacroAccuracy = metrics.MacroAccuracy,
            MicroAccuracy = metrics.MicroAccuracy,
            LogLoss = metrics.LogLoss,
            LogLossReduction = metrics.LogLossReduction
        };
    }

    public async Task<TrainingResult> TrainSmellTypeClassificationModel(string trainingDataPath)
    {
        var dataView = _mlContext.Data.LoadFromTextFile<SmellTypeTrainingData>(
            trainingDataPath,
            hasHeader: true,
            separatorChar: ',');

        var split = _mlContext.Data.TrainTestSplit(dataView, testFraction: 0.2);

        var pipeline = _mlContext.Transforms.Conversion.MapValueToKey("Label", nameof(SmellTypeTrainingData.SmellType))
                                                       .Append(_mlContext.Transforms.Concatenate("Features",
                                                           nameof(CodeFeatures.CyclomaticComplexity),
                                                           nameof(CodeFeatures.LinesOfCode),
                                                           nameof(CodeFeatures.NumberOfParameters),
                                                           nameof(CodeFeatures.NestingDepth),
                                                           nameof(CodeFeatures.NumberOfDependencies),
                                                           nameof(CodeFeatures.NumberOfLocalVariables),
                                                           nameof(CodeFeatures.NumberOfBranches),
                                                           nameof(CodeFeatures.FanOut),
                                                           nameof(CodeFeatures.LongestIdentifierLength)))
                                                       .Append(_mlContext.Transforms.NormalizeMinMax("Features"))
                                                       .Append(_mlContext.MulticlassClassification.Trainers.LbfgsMaximumEntropy(labelColumnName: "Label", featureColumnName: "Features"))
                                                       .Append(_mlContext.Transforms.Conversion.MapKeyToValue("PredictedLabel"));

        var model = pipeline.Fit(split.TrainSet);
        var predictions = model.Transform(split.TestSet);
        var metrics = _mlContext.MulticlassClassification.Evaluate(predictions);

        return new TrainingResult
        {
            Model = model,
            MacroAccuracy = metrics.MacroAccuracy,
            MicroAccuracy = metrics.MicroAccuracy,
            LogLoss = metrics.LogLoss,
            LogLossReduction = metrics.LogLossReduction
        };
    }

    public async Task<TrainingResult> TrainHotPathRiskModel(string trainingDataPath)
    {
        var dataView = _mlContext.Data.LoadFromTextFile<HotPathRiskData>(
            trainingDataPath,
            hasHeader: true,
            separatorChar: ',');

        var split = _mlContext.Data.TrainTestSplit(dataView, testFraction: 0.2);

        var pipeline = _mlContext.Transforms.Concatenate("Features",
                                                nameof(CodeFeatures.NumberOfAllocations),
                                                nameof(CodeFeatures.HasLinqUsage),
                                                nameof(CodeFeatures.NumberOfStringConcatenations),
                                                nameof(CodeFeatures.CyclomaticComplexity),
                                                nameof(CodeFeatures.HasLoop),
                                                nameof(CodeFeatures.NumberOfAsyncCalls))
                                            .Append(_mlContext.Transforms.NormalizeMinMax("Features"));
                                            //.Append(_mlContext.BinaryClassification.Trainers.FastTree(labelColumnName: nameof(HotPathRiskData.IsHotPath), featureColumnName: "Features", numberOfLeaves: 20, numberOfTrees: 100));

        var model = pipeline.Fit(split.TrainSet);
        var predictions = model.Transform(split.TestSet);
        var metrics = _mlContext.BinaryClassification.Evaluate(predictions);

        return new TrainingResult
        {
            Model = model,
            Accuracy = metrics.Accuracy,
            Auc = metrics.AreaUnderRocCurve,
            F1Score = metrics.F1Score
        };
    }

    public async Task ExportToOnnx(ITransformer model, DataViewSchema inputSchema, string outputPath)
    {
        using var stream = File.Create(outputPath);
        //_mlContext.Model.ConvertToOnnx(model, inputSchema, stream);
    }
}