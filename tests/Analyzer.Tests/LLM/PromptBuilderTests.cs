using System.Collections.Generic;
using Analyzer.Core.Enums;
using Analyzer.Core.Models;
using Analyzer.LLM.Prompts;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Xunit;

namespace Analyzer.Tests.LLM;

public class PromptBuilderTests
{
    [Fact]
    public void BuildSuggestionPrompt_ContainsIssueDetails()
    {
        var builder = new PromptBuilder();
        var issue = CreateTestIssue();
        var code = "public void Test() { }";

        var (systemPrompt, userPrompt) = builder.BuildSuggestionPrompt(issue, code);

        systemPrompt.Should().NotBeEmpty();
        userPrompt.Should().Contain(issue.Title);
        userPrompt.Should().Contain(issue.Description);
        userPrompt.Should().Contain(issue.Severity.ToString());
        userPrompt.Should().Contain(issue.Category.ToString());
    }

    [Fact]
    public void BuildSuggestionPrompt_MasksPII()
    {
        var builder = new PromptBuilder();
        var issue = CreateTestIssue();
        var code = @"
                    string password = ""MySecretPassword"";
                    string apiKey = ""sk-1234567890"";
                    string email = ""user@example.com"";
                    ";

        var (_, userPrompt) = builder.BuildSuggestionPrompt(issue, code);

        userPrompt.Should().Contain("[REDACTED]");
        userPrompt.Should().NotContain("MySecretPassword");
        userPrompt.Should().NotContain("sk-1234567890");
        userPrompt.Should().Contain("[EMAIL_REDACTED]");
    }

    [Fact]
    public void BuildBatchPrompt_IncludesAllIssues()
    {
        var builder = new PromptBuilder();
        var issues = new List<AnalysisIssue>
        {
            CreateTestIssue("Issue 1"),
            CreateTestIssue("Issue 2"),
            CreateTestIssue("Issue 3")
        };

        var prompt = builder.BuildBatchPrompt(issues);

        prompt.Should().Contain("Issue 1");
        prompt.Should().Contain("Issue 2");
        prompt.Should().Contain("Issue 3");
        prompt.Should().Contain("3");
    }

    private AnalysisIssue CreateTestIssue(string title = "Test Issue")
    {
        return new AnalysisIssue
        {
            Id = "test-1",
            Title = title,
            Description = "Test description",
            Severity = IssueSeverity.Warning,
            Category = IssueCategory.Maintainability,
            Location = Location.None,
            Metadata = new Dictionary<string, object>
            {
                ["Complexity"] = 10
            }
        };
    }
}
