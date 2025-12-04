using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Analyzer.Core.Enums;
using Analyzer.Core.Interfaces;
using Analyzer.Core.Models;
using Analyzer.Embeddings.Chunking;
using Analyzer.Embeddings.VectorStore;
using Analyzer.LLM.Engine;
using Analyzer.ML.FeatureExtraction;
using Analyzer.ML.Inference;
using Analyzer.Roslyn.AsyncConcurrency;
using Analyzer.Roslyn.Maintainability;
using Analyzer.Roslyn.Performance;
using Analyzer.Roslyn.Security;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.MSBuild;
using AnalysisContext = Analyzer.Core.Models.AnalysisContext;
using AnalysisResult = Analyzer.Core.Models.AnalysisResult;

namespace Analyzer.Orchestrator;

public class AnalysisOrchestrator
{
    private readonly List<DiagnosticAnalyzer> _analyzers;
    private readonly AstFeatureExtractor _featureExtractor;
    private readonly OnnxModelPredictor? _mlPredictor;
    private readonly SqliteVectorStore? _embeddingStore;
    private readonly LLMSuggestionEngine? _llmEngine;
    private readonly CodeChunker _chunker;

    public AnalysisOrchestrator(
        OnnxModelPredictor? mlPredictor = null,
        SqliteVectorStore? embeddingStore = null,
        LLMSuggestionEngine? llmEngine = null)
    {
        _analyzers = InitializeAnalyzers();
        _featureExtractor = new AstFeatureExtractor();
        _mlPredictor = mlPredictor;
        _embeddingStore = embeddingStore;
        _llmEngine = llmEngine;
        _chunker = new CodeChunker();
    }

    public async Task<AnalysisResult> AnalyzeRepositoryAsync(AnalysisContext context, CancellationToken cancellationToken = default)
    {
        var allIssues = new List<AnalysisIssue>();
        var filesAnalyzed = 0;
        var linesOfCode = 0;
        var mlPredictionsExecuted = 0;
        var embeddingSearchesExecuted = 0;
        var llmCallsExecuted = 0;

        // Initialize embedding store if enabled
        if (_embeddingStore != null && context.Options.EnableEmbeddingSearch)
        {
            await _embeddingStore.InitializeAsync();
        }

        // Load solution/projects
        var workspace = await LoadWorkspaceAsync(context.RepositoryPath, context.TargetProjects, cancellationToken);

        foreach (var project in workspace.CurrentSolution.Projects)
        {
            var compilation = await project.GetCompilationAsync(cancellationToken);
            if (compilation == null)
                continue;

            foreach (var syntaxTree in compilation.SyntaxTrees)
            {
                filesAnalyzed++;
                var root = await syntaxTree.GetRootAsync(cancellationToken);
                linesOfCode += syntaxTree.GetText().Lines.Count;

                // Run Roslyn analyzers
                var issues = await RunAnalyzersAsync(compilation, syntaxTree, cancellationToken);
                allIssues.AddRange(issues);

                // Extract features and run ML predictions
                if (_mlPredictor != null && context.Options.EnableMlPredictions)
                {
                    var semanticModel = compilation.GetSemanticModel(syntaxTree);
                    var features = _featureExtractor.ExtractFeatures(root, semanticModel);

                    foreach (var issue in issues)
                    {
                        try
                        {
                            var prediction = await _mlPredictor.PredictSeverityAsync(issue, cancellationToken);
                            issue.Metadata["MlPredictedSeverity"] = prediction.PredictedLabel;
                            issue.Metadata["MlConfidence"] = prediction.Confidence;
                            mlPredictionsExecuted++;
                        }
                        catch { /* Continue on prediction errors */ }
                    }
                }

                // Index code in embedding store
                if (_embeddingStore != null && context.Options.EnableEmbeddingSearch)
                {
                    var chunks = _chunker.ChunkSemanticBlocks(syntaxTree.ToString(), syntaxTree);
                    foreach (var chunk in chunks)
                    {
                        var metadata = new Dictionary<string, object>
                        {
                            ["file"] = syntaxTree.FilePath,
                            ["type"] = chunk.ChunkType.ToString(),
                            ["identifier"] = chunk.Identifier
                        };
                        await _embeddingStore.IndexCodeAsync(chunk.Code, $"{syntaxTree.FilePath}:{chunk.Identifier}", metadata, cancellationToken);
                    }
                }
            }
        }

        // Search for similar issues using embeddings
        if (_embeddingStore != null && context.Options.EnableEmbeddingSearch)
        {
            foreach (var issue in allIssues.Take(50)) // Limit for performance
            {
                try
                {
                    var sourceCode = GetIssueSourceCode(issue);
                    if (!string.IsNullOrEmpty(sourceCode))
                    {
                        var similarResults = await _embeddingStore.SearchSimilarAsync(sourceCode, 5, cancellationToken);
                        issue.SimilarIssues.AddRange(similarResults.Select(r => new SimilarIssueReference
                        {
                            IssueId = r.CodeId,
                            SimilarityScore = r.SimilarityScore,
                            Description = $"Similar code in {r.Metadata.GetValueOrDefault("file", "unknown")}"
                        }));
                        embeddingSearchesExecuted++;
                    }
                }
                catch { /* Continue on search errors */ }
            }
        }

        // Generate LLM suggestions
        if (_llmEngine != null && context.Options.EnableLlmSuggestions)
        {
            var criticalIssues = allIssues
                .Where(i => i.Severity >= IssueSeverity.Warning)
                .Take(context.Options.MaxLlmCallsPerRun)
                .ToList();

            foreach (var issue in criticalIssues)
            {
                try
                {
                    var sourceCode = GetIssueSourceCode(issue);
                    var suggestion = await _llmEngine.GenerateSuggestionAsync(issue, sourceCode, cancellationToken);
                    issue.LLMSuggestion = suggestion.Suggestion;
                    issue.Metadata["LlmDiffPatch"] = suggestion.DiffPatch ?? "";
                    issue.Metadata["LlmSafetyPassed"] = suggestion.SafetyCheckPassed;
                    llmCallsExecuted++;
                }
                catch { /* Continue on LLM errors */ }
            }
        }

        // Aggregate results
        var statistics = new AnalysisStatistics
        {
            TotalIssues = allIssues.Count,
            IssuesBySeverity = allIssues.GroupBy(i => i.Severity).ToDictionary(g => g.Key, g => g.Count()),
            IssuesByCategory = allIssues.GroupBy(i => i.Category).ToDictionary(g => g.Key, g => g.Count()),
            FilesAnalyzed = filesAnalyzed,
            LinesOfCode = linesOfCode,
            MlPredictionsExecuted = mlPredictionsExecuted,
            EmbeddingSearchesExecuted = embeddingSearchesExecuted,
            LlmCallsExecuted = llmCallsExecuted
        };

        return new AnalysisResult
        {
            Context = context,
            Issues = allIssues,
            Statistics = statistics,
            CompletedTime = DateTime.UtcNow
        };
    }

    private async Task<MSBuildWorkspace> LoadWorkspaceAsync(string repositoryPath, List<string> targetProjects, CancellationToken cancellationToken)
    {
        Microsoft.Build.Locator.MSBuildLocator.RegisterDefaults();
        var workspace = MSBuildWorkspace.Create();

        if (targetProjects.Any())
        {
            foreach (var projectPath in targetProjects)
            {
                var fullPath = Path.Combine(repositoryPath, projectPath);
                if (File.Exists(fullPath))
                {
                    await workspace.OpenProjectAsync(fullPath, cancellationToken: cancellationToken);
                }
            }
        }
        else
        {
            // Load all .csproj files
            var projectFiles = Directory.GetFiles(repositoryPath, "*.csproj", SearchOption.AllDirectories);
            foreach (var projectFile in projectFiles)
            {
                await workspace.OpenProjectAsync(projectFile, cancellationToken: cancellationToken);
            }
        }

        return workspace;
    }

    private async Task<List<AnalysisIssue>> RunAnalyzersAsync(
        Compilation compilation,
        SyntaxTree syntaxTree,
        CancellationToken cancellationToken)
    {
        var issues = new List<AnalysisIssue>();
        var semanticModel = compilation.GetSemanticModel(syntaxTree);

        foreach (var analyzer in _analyzers)
        {
            var analyzerOptions = new AnalyzerOptions(ImmutableArray<AdditionalText>.Empty);

            var compilationWithAnalyzers = compilation.WithAnalyzers(
                ImmutableArray.Create(analyzer),
                analyzerOptions,
                cancellationToken);

            var diagnostics = await compilationWithAnalyzers.GetAnalyzerDiagnosticsAsync(cancellationToken);

            foreach (var diagnostic in diagnostics.Where(d => d.Location.SourceTree == syntaxTree))
            {
                issues.Add(new AnalysisIssue
                {
                    Id = $"{diagnostic.Id}_{diagnostic.Location.GetHashCode()}",
                    Title = diagnostic.Descriptor.Title.ToString(),
                    Description = diagnostic.GetMessage(),
                    Severity = MapSeverity(diagnostic.Severity),
                    Category = DetermineCategory(diagnostic.Descriptor.Category),
                    Location = diagnostic.Location,
                    Metadata = new Dictionary<string, object>
                    {
                        ["DiagnosticId"] = diagnostic.Id,
                        ["HelpLink"] = diagnostic.Descriptor.HelpLinkUri ?? ""
                    }
                });
            }
        }

        return issues;
    }

    private List<DiagnosticAnalyzer> InitializeAnalyzers()
    {
        return new List<DiagnosticAnalyzer>
        {
            // Maintainability
            new ComplexityAnalyzer(),
            new LongMethodAnalyzer(),
            new ParameterCountAnalyzer(),
            new NestingDepthAnalyzer(),
            new LargeClassAnalyzer(),
            new GodClassAnalyzer(),
            new CohesionAnalyzer(),
            new CouplingAnalyzer(),

            // Performance
            new BoxingAnalyzer(),
            new StringConcatenationAnalyzer(),
            new LinqPerformanceAnalyzer(),
            new MultipleEnumerationAnalyzer(),
            new AllocationAnalyzer(),
            new ClosureAllocationAnalyzer(),
            new DelegateAllocationAnalyzer(),
            new ExceptionPerformanceAnalyzer(),
            new CollectionInitializationAnalyzer(),
            new ReflectionPerformanceAnalyzer(),

            // Security
            new SqlInjectionAnalyzer(),
            new WeakCryptographyAnalyzer(),
            new HardcodedCredentialAnalyzer(),
            new PathTraversalAnalyzer(),
            new XssVulnerabilityAnalyzer(),

            // Async/Concurrency
            new AsyncVoidAnalyzer(),
            new ConfigureAwaitAnalyzer(),
            new DeadlockRiskAnalyzer(),
            new FireAndForgetAnalyzer()
        };
    }

    private IssueSeverity MapSeverity(DiagnosticSeverity severity)
    {
        return severity switch
        {
            DiagnosticSeverity.Error => IssueSeverity.Error,
            DiagnosticSeverity.Warning => IssueSeverity.Warning,
            DiagnosticSeverity.Info => IssueSeverity.Info,
            _ => IssueSeverity.Info
        };
    }

    private IssueCategory DetermineCategory(string category)
    {
        return category.ToLowerInvariant() switch
        {
            var c when c.Contains("performance") => IssueCategory.Performance,
            var c when c.Contains("security") => IssueCategory.Security,
            var c when c.Contains("async") => IssueCategory.AsyncConcurrency,
            var c when c.Contains("architecture") => IssueCategory.Architecture,
            var c when c.Contains("clean") => IssueCategory.CleanCode,
            var c when c.Contains("test") => IssueCategory.Testability,
            _ => IssueCategory.Maintainability
        };
    }

    private string GetIssueSourceCode(AnalysisIssue issue)
    {
        try
        {
            var sourceTree = issue.Location.SourceTree;
            if (sourceTree == null)
                return "";

            var span = issue.Location.SourceSpan;
            var text = sourceTree.GetText().GetSubText(span);
            return text.ToString();
        }
        catch
        {
            return "";
        }
    }
}