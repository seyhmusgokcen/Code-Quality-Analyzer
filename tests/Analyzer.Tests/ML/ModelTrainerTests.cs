using System.IO;
using System.Threading.Tasks;
using Analyzer.ML.Training;
using FluentAssertions;
using Xunit;

namespace Analyzer.Tests.ML;

public class ModelTrainerTests
{
    [Fact]
    public async Task TrainSeverityPredictionModel_WithValidData_Succeeds()
    {
        var trainingData = CreateMockTrainingData();
        var trainer = new ModelTrainer();

        try
        {
            var result = await trainer.TrainSeverityPredictionModel(trainingData);

            result.Should().NotBeNull();
            result.Model.Should().NotBeNull();
            result.MacroAccuracy.Should().BeInRange(0, 1);
            result.MicroAccuracy.Should().BeInRange(0, 1);
        }
        finally
        {
            File.Delete(trainingData);
        }
    }

    [Fact]
    public async Task TrainHotPathRiskModel_WithValidData_Succeeds()
    {
        var trainingData = CreateMockHotPathData();
        var trainer = new ModelTrainer();

        try
        {
            var result = await trainer.TrainHotPathRiskModel(trainingData);

            result.Should().NotBeNull();
            result.Model.Should().NotBeNull();
            result.Accuracy.Should().BeInRange(0, 1);
            result.Auc.Should().BeInRange(0, 1);
        }
        finally
        {
            File.Delete(trainingData);
        }
    }

    [Fact]
    public async Task TrainSmellTypeModel_WithValidData_Succeeds()
    {
        var trainingData = CreateMockSmellTypeData();
        var trainer = new ModelTrainer();

        try
        {
            var result = await trainer.TrainSmellTypeClassificationModel(trainingData);

            result.Should().NotBeNull();
            result.Model.Should().NotBeNull();
            result.MacroAccuracy.Should().BeInRange(0, 1);
        }
        finally
        {
            File.Delete(trainingData);
        }
    }

    private string CreateMockTrainingData()
    {
        var tempFile = Path.GetTempFileName();
        var csv = @"CyclomaticComplexity,LinesOfCode,NumberOfParameters,NestingDepth,NumberOfDependencies,NumberOfBranches,NumberOfReturns,CommentDensity,FanIn,FanOut,Severity
                    15,50,3,4,8,10,2,0.1,2,5,Error
                    8,30,2,2,4,5,1,0.2,1,3,Warning
                    3,10,1,1,2,2,1,0.3,1,2,Info
                    20,80,5,5,12,15,3,0.05,3,8,Critical
                    12,45,4,3,7,8,2,0.15,2,6,Warning
                    5,20,2,2,3,3,1,0.25,1,3,Info";

        File.WriteAllText(tempFile, csv);
        return tempFile;
    }

    private string CreateMockHotPathData()
    {
        var tempFile = Path.GetTempFileName();
        var csv = @"NumberOfAllocations,HasLinqUsage,NumberOfStringConcatenations,CyclomaticComplexity,HasLoop,NumberOfAsyncCalls,IsHotPath
                    10,1,5,8,1,2,true
                    2,0,1,3,0,0,false
                    15,1,8,12,1,5,true
                    1,0,0,2,0,1,false
                    8,1,4,7,1,3,true
                    3,0,2,4,0,1,false";

        File.WriteAllText(tempFile, csv);
        return tempFile;
    }

    private string CreateMockSmellTypeData()
    {
        var tempFile = Path.GetTempFileName();
        var csv = @"CyclomaticComplexity,LinesOfCode,NumberOfParameters,NestingDepth,NumberOfDependencies,NumberOfLocalVariables,NumberOfBranches,FanOut,LongestIdentifierLength,SmellType
                    15,50,3,4,8,5,10,5,25,Complexity
                    8,200,2,2,4,3,5,3,20,LongMethod
                    3,30,8,1,2,2,2,2,15,TooManyParams
                    20,80,3,5,12,6,15,8,30,GodClass";

        File.WriteAllText(tempFile, csv);
        return tempFile;
    }
}