using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Analyzer.Core.Models;

namespace Analyzer.Orchestrator.Export;

public class JsonExporter
{
    public async Task ExportAsync(AnalysisResult result, string outputPath)
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        var json = JsonSerializer.Serialize(new
        {
            result.Context.RepositoryPath,
            result.Statistics.TotalIssues,
            result.Statistics.FilesAnalyzed,
            result.Statistics.LinesOfCode,
            CompletedAt = result.CompletedTime,
            Duration = result.Duration.TotalSeconds,
            Issues = result.Issues.Select(i => new
            {
                i.Id,
                i.Title,
                i.Description,
                Severity = i.Severity.ToString(),
                Category = i.Category.ToString(),
                Location = i.Location.GetLineSpan().Path,
                Line = i.Location.GetLineSpan().StartLinePosition.Line + 1,
                i.Suggestion,
                i.LLMSuggestion,
                SimilarIssuesCount = i.SimilarIssues.Count
            })
        }, options);

        await File.WriteAllTextAsync(outputPath, json);
    }
}