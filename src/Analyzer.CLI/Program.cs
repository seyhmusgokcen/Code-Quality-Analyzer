using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Analyzer.Core.Enums;
using Analyzer.Core.Models;
using Analyzer.Embeddings.VectorStore;
using Analyzer.LLM.Clients;
using Analyzer.LLM.Engine;
using Analyzer.ML.Inference;
using Analyzer.ML.Training;
using Analyzer.Orchestrator;
using Analyzer.Orchestrator.Export;

namespace Analyzer.CLI;

class Program
{
    static async Task<int> Main(string[] args)
    {
        if (args.Length == 0)
        {
            PrintUsage();
            return 1;
        }

        var command = args[0].ToLowerInvariant();

        try
        {
            return command switch
            {
                "scan" => await HandleScanCommand(args),
                "train" => await HandleTrainCommand(args),
                "serve" => await HandleServeCommand(args),
                "suggest" => await HandleSuggestCommand(args),
                _ => HandleUnknownCommand(command)
            };
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"Error: {ex.Message}");
            Console.ResetColor();
            return 1;
        }
    }

    static async Task<int> HandleScanCommand(string[] args)
    {
        var repositoryPath = args.Length > 1 ? args[1] : Directory.GetCurrentDirectory();
        var outputPath = args.Length > 2 ? args[2] : "analysis-results.json";
        var enableMl = args.Contains("--ml");
        var enableEmbeddings = args.Contains("--embeddings");
        var enableLlm = args.Contains("--llm");

        Console.WriteLine($"Scanning repository: {repositoryPath}");
        Console.WriteLine($"ML Predictions: {(enableMl ? "Enabled" : "Disabled")}");
        Console.WriteLine($"Embedding Search: {(enableEmbeddings ? "Enabled" : "Disabled")}");
        Console.WriteLine($"LLM Suggestions: {(enableLlm ? "Enabled" : "Disabled")}");

        // Initialize components
        OnnxModelPredictor? mlPredictor = null;
        if (enableMl)
        {
            mlPredictor = new OnnxModelPredictor();
            // In production, load models: await mlPredictor.LoadModelsAsync(...)
        }

        SqliteVectorStore? embeddingStore = null;
        if (enableEmbeddings)
        {
            embeddingStore = new SqliteVectorStore("embeddings.db");
        }

        LLMSuggestionEngine? llmEngine = null;
        if (enableLlm)
        {
            /* Important. Api Key has to define in here*/
            string apiKey = string.Empty;
            var llmClient = new OpenAIClient(apiKey);
            llmEngine = new LLMSuggestionEngine(llmClient);
        }

        var orchestrator = new AnalysisOrchestrator(mlPredictor, embeddingStore, llmEngine);

        var context = new AnalysisContext
        {
            RepositoryPath = repositoryPath,
            TargetProjects = new List<string>(),
            Options = new AnalysisOptions
            {
                EnableMlPredictions = enableMl,
                EnableEmbeddingSearch = enableEmbeddings,
                EnableLlmSuggestions = enableLlm,
                MaxLlmCallsPerRun = 20
            }
        };

        Console.WriteLine("Starting analysis...");
        var result = await orchestrator.AnalyzeRepositoryAsync(context);

        Console.WriteLine($"\nAnalysis complete!");
        Console.WriteLine($"Total Issues: {result.Statistics.TotalIssues}");
        Console.WriteLine($"Files Analyzed: {result.Statistics.FilesAnalyzed}");
        Console.WriteLine($"Duration: {result.Duration.TotalSeconds:F2}s");

        // Export results
        var jsonExporter = new JsonExporter();
        await jsonExporter.ExportAsync(result, outputPath);
        Console.WriteLine($"\nResults exported to: {outputPath}");

        if (outputPath.EndsWith(".json"))
        {
            var htmlPath = outputPath.Replace(".json", ".html");
            var htmlExporter = new HtmlExporter();
            await htmlExporter.ExportAsync(result, htmlPath);
            Console.WriteLine($"HTML report: {htmlPath}");
        }

        return 0;
    }

    static async Task<int> HandleTrainCommand(string[] args)
    {
        if (args.Length < 2)
        {
            Console.WriteLine("Usage: train <training-data-path> [output-path]");
            return 1;
        }

        var trainingDataPath = args[1];
        var outputPath = args.Length > 2 ? args[2] : "models";

        Console.WriteLine($"Training models with data: {trainingDataPath}");

        var trainer = new ModelTrainer();

        Console.WriteLine("Training Severity Prediction Model...");
        var severityResult = await trainer.TrainSeverityPredictionModel(trainingDataPath);
        Console.WriteLine($"  Macro Accuracy: {severityResult.MacroAccuracy:P2}");

        Console.WriteLine("Training Smell Type Classification Model...");
        var smellResult = await trainer.TrainSmellTypeClassificationModel(trainingDataPath);
        Console.WriteLine($"  Macro Accuracy: {smellResult.MacroAccuracy:P2}");

        Console.WriteLine("Training Hot Path Risk Model...");
        var hotPathResult = await trainer.TrainHotPathRiskModel(trainingDataPath);
        Console.WriteLine($"  Accuracy: {hotPathResult.Accuracy:P2}");

        Console.WriteLine($"\nModels trained successfully!");
        Console.WriteLine($"Export to ONNX: {outputPath}");

        return 0;
    }

    static async Task<int> HandleServeCommand(string[] args)
    {
        Console.WriteLine("Starting analysis server...");
        Console.WriteLine("Server mode not yet implemented");
        await Task.Delay(100);
        return 0;
    }

    static async Task<int> HandleSuggestCommand(string[] args)
    {
        if (args.Length < 2)
        {
            Console.WriteLine("Usage: suggest <code-file>");
            return 1;
        }

        var codeFile = args[1];
        var code = await File.ReadAllTextAsync(codeFile);

        Console.WriteLine("Generating suggestions...");

        /* Important. Api Key has to define in here*/
        string apiKey = string.Empty;
        var llmClient = new OpenAIClient(apiKey);
        var engine = new LLMSuggestionEngine(llmClient);

        // Create a mock issue for demonstration
        var issue = new AnalysisIssue
        {
            Id = "demo",
            Title = "Code Quality Issue",
            Description = "Analyze this code for improvements",
            Severity = IssueSeverity.Warning,
            Category = IssueCategory.Maintainability,
            Location = Microsoft.CodeAnalysis.Location.None
        };

        var suggestion = await engine.GenerateSuggestionAsync(issue, code);

        Console.WriteLine("\n=== Suggestion ===");
        Console.WriteLine(suggestion.Suggestion);

        if (!string.IsNullOrEmpty(suggestion.DiffPatch))
        {
            Console.WriteLine("\n=== Diff Patch ===");
            Console.WriteLine(suggestion.DiffPatch);
        }

        return 0;
    }

    static int HandleUnknownCommand(string command)
    {
        Console.WriteLine($"Unknown command: {command}");
        PrintUsage();
        return 1;
    }

    static void PrintUsage()
    {
        Console.WriteLine("AI-Powered Code Quality Analyzer for .NET");
        Console.WriteLine("\nUsage:");
        Console.WriteLine("  scan [repository-path] [output-path] [--ml] [--embeddings] [--llm]");
        Console.WriteLine("    Scan a repository and generate analysis report");
        Console.WriteLine("\n  train <training-data> [output-path]");
        Console.WriteLine("    Train ML models from training data");
        Console.WriteLine("\n  serve");
        Console.WriteLine("    Start analysis server");
        Console.WriteLine("\n  suggest <code-file>");
        Console.WriteLine("    Generate AI suggestions for code file");
    }
}