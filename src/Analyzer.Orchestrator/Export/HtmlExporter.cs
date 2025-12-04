using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Analyzer.Core.Models;

namespace Analyzer.Orchestrator.Export;

public class HtmlExporter
{
    public async Task ExportAsync(AnalysisResult result, string outputPath)
    {
        var html = new StringBuilder();
        html.AppendLine("<!DOCTYPE html>");
        html.AppendLine("<html><head><meta charset='utf-8'><title>Code Analysis Report</title>");
        html.AppendLine("<style>");
        html.AppendLine("body{font-family:Arial,sans-serif;margin:20px;background:#f5f5f5}");
        html.AppendLine("h1{color:#333}.summary{background:#fff;padding:20px;margin-bottom:20px;border-radius:8px;box-shadow:0 2px 4px rgba(0,0,0,0.1)}");
        html.AppendLine(".issue{background:#fff;padding:15px;margin-bottom:10px;border-left:4px solid #ccc;border-radius:4px}");
        html.AppendLine(".critical{border-left-color:#d32f2f}.error{border-left-color:#f57c00}.warning{border-left-color:#fbc02d}.info{border-left-color:#1976d2}");
        html.AppendLine(".code{background:#f5f5f5;padding:10px;border-radius:4px;font-family:monospace;overflow-x:auto}");
        html.AppendLine("</style></head><body>");

        html.AppendLine($"<h1>Code Quality Analysis Report</h1>");
        html.AppendLine("<div class='summary'>");
        html.AppendLine($"<p><strong>Repository:</strong> {result.Context.RepositoryPath}</p>");
        html.AppendLine($"<p><strong>Total Issues:</strong> {result.Statistics.TotalIssues}</p>");
        html.AppendLine($"<p><strong>Files Analyzed:</strong> {result.Statistics.FilesAnalyzed}</p>");
        html.AppendLine($"<p><strong>Lines of Code:</strong> {result.Statistics.LinesOfCode:N0}</p>");
        html.AppendLine($"<p><strong>Duration:</strong> {result.Duration.TotalSeconds:F2}s</p>");
        html.AppendLine("</div>");

        html.AppendLine("<h2>Issues</h2>");
        foreach (var issue in result.Issues.OrderByDescending(i => i.Severity))
        {
            var severityClass = issue.Severity.ToString().ToLower();
            html.AppendLine($"<div class='issue {severityClass}'>");
            html.AppendLine($"<h3>{issue.Title}</h3>");
            html.AppendLine($"<p><strong>Severity:</strong> {issue.Severity} | <strong>Category:</strong> {issue.Category}</p>");
            html.AppendLine($"<p><strong>Location:</strong> {issue.Location.GetLineSpan().Path}:{issue.Location.GetLineSpan().StartLinePosition.Line + 1}</p>");
            html.AppendLine($"<p>{issue.Description}</p>");
            if (!string.IsNullOrEmpty(issue.LLMSuggestion))
            {
                html.AppendLine($"<details><summary>AI Suggestion</summary><div class='code'>{System.Net.WebUtility.HtmlEncode(issue.LLMSuggestion)}</div></details>");
            }
            html.AppendLine("</div>");
        }

        html.AppendLine("</body></html>");
        await File.WriteAllTextAsync(outputPath, html.ToString());
    }
}