using System.Collections.Generic;
using System.Linq;
using Analyzer.Core.Extensions;
using Analyzer.Core.Models;

namespace Analyzer.LLM.Prompts;

public class PromptBuilder
{
    public (string systemPrompt, string userPrompt) BuildSuggestionPrompt(
        AnalysisIssue issue,
        string sourceCode)
    {
        var systemPrompt = BuildSystemPrompt();
        var userPrompt = BuildUserPromptForIssue(issue, sourceCode);
        return (systemPrompt, userPrompt);
    }

    public string BuildSystemPrompt()
    {
        return @"You are a senior C# software engineer and code quality expert with deep expertise in:
                    - Performance optimization and memory management
                    - Security best practices and vulnerability detection
                    - Async/await patterns and concurrency
                    - SOLID principles and design patterns
                    - Clean code and maintainability

                    Your role is to analyze code quality issues and provide:
                    1. Clear explanation of the problem and its impact
                    2. Specific, actionable refactoring steps
                    3. Example code showing the improvement
                    4. Trade-offs and considerations

                    Be concise, practical, and always provide working code examples when applicable.";
    }

    public string BuildUserPromptForIssue(AnalysisIssue issue, string sourceCode)
    {
        var maskedCode = MaskPii(sourceCode);
        var location = issue.Location.ToDisplayString();

        return $@"## Code Issue Analysis Request

                **Issue ID:** {issue.Id}
                **Title:** {issue.Title}
                **Severity:** {issue.Severity}
                **Category:** {issue.Category}
                **Location:** {location}

                **Description:**
                {issue.Description}

                **Source Code:**
                ```csharp
                {maskedCode}
                ```

                **Additional Context:**
                {BuildContextFromMetadata(issue.Metadata)}

                Please provide:
                1. **Root Cause Analysis**: Why is this an issue?
                2. **Impact Assessment**: What problems could this cause?
                3. **Refactoring Suggestion**: How should it be fixed?
                4. **Example Code**: Show the improved implementation
                5. **Considerations**: Any trade-offs or edge cases to consider

                Format your response clearly with markdown sections.";
    }

    public string BuildBatchPrompt(List<AnalysisIssue> issues)
    {
        var issuesList = string.Join("\n", issues.Select((issue, index) => $"{index + 1}. [{issue.Severity}] {issue.Title} - {issue.Description}"));

        return $@"## Multiple Code Issues Analysis

                Analyze these {issues.Count} code quality issues and provide prioritized recommendations:

                {issuesList}

                Provide:
                1. Priority ranking (which to fix first and why)
                2. Common patterns across issues
                3. High-level refactoring strategy
                4. Quick wins vs long-term improvements";
    }

    private string MaskPii(string code)
    {
        var masked = code;

        // Mask connection strings
        masked = System.Text.RegularExpressions.Regex.Replace(
            masked,
            @"(ConnectionString|connStr|connection)\s*=\s*""[^""]+""",
            "$1=\"[REDACTED]\"",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        // Mask API keys and tokens
        masked = System.Text.RegularExpressions.Regex.Replace(
            masked,
            @"(ApiKey|api_key|AccessToken|access_token|Bearer)\s*=\s*""[^""]+""",
            "$1=\"[REDACTED]\"",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        // Mask passwords
        masked = System.Text.RegularExpressions.Regex.Replace(
            masked,
            @"(Password|pwd|passwd|secret)\s*=\s*""[^""]+""",
            "$1=\"[REDACTED]\"",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        // Mask email addresses
        masked = System.Text.RegularExpressions.Regex.Replace(
            masked,
            @"\b[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Z|a-z]{2,}\b",
            "[EMAIL_REDACTED]");

        // Mask IP addresses
        masked = System.Text.RegularExpressions.Regex.Replace(
            masked,
            @"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b",
            "[IP_REDACTED]");

        return masked;
    }

    private string BuildContextFromMetadata(Dictionary<string, object> metadata)
    {
        if (metadata.Count == 0)
            return "No additional context available.";

        var context = new System.Text.StringBuilder();
        foreach (var kvp in metadata)
        {
            if (kvp.Value != null)
            {
                context.AppendLine($"- {kvp.Key}: {kvp.Value}");
            }
        }
        return context.ToString();
    }
}