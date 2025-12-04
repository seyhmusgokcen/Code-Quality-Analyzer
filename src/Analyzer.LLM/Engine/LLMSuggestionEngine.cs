using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Analyzer.Core.Interfaces;
using Analyzer.Core.Models;
using Analyzer.LLM.Clients;
using Analyzer.LLM.DiffGeneration;
using Analyzer.LLM.Models;
using Analyzer.LLM.Prompts;
using Analyzer.LLM.Resilience;
using Analyzer.LLM.Safety;

namespace Analyzer.LLM.Engine;

public class LLMSuggestionEngine : ILLMSuggestionEngine
{
    private readonly ILLMClient _client;
    private readonly PromptBuilder _promptBuilder;
    private readonly DiffPatchGenerator _diffGenerator;
    private readonly SafetyFilter _safetyFilter;
    private readonly RetryPolicy _retryPolicy;
    private readonly int _maxConcurrency;

    public LLMSuggestionEngine(ILLMClient client, int maxRetries = 3, int maxConcurrency = 5)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        _promptBuilder = new PromptBuilder();
        _diffGenerator = new DiffPatchGenerator();
        _safetyFilter = new SafetyFilter();
        _retryPolicy = new RetryPolicy(maxRetries);
        _maxConcurrency = maxConcurrency;
    }

    public async Task<LLMSuggestion> GenerateSuggestionAsync(AnalysisIssue issue, string sourceCode, CancellationToken cancellationToken = default)
    {
        try
        {
            var (systemPrompt, userPrompt) = _promptBuilder.BuildSuggestionPrompt(issue, sourceCode);

            var response = await _retryPolicy.ExecuteAsync(async () =>
            {
                return await _client.GenerateCompletionAsync(
                    new LLMRequest
                    {
                        SystemPrompt = systemPrompt,
                        UserPrompt = userPrompt,
                        Temperature = 0.3, // Lower temperature for more focused responses
                        MaxTokens = 1000
                    },
                    cancellationToken);
            }, cancellationToken);

            if (!response.Success)
            {
                return new LLMSuggestion
                {
                    IssueId = issue.Id,
                    Suggestion = $"Failed to generate suggestion: {response.ErrorMessage}",
                    Confidence = 0,
                    SafetyCheckPassed = false,
                    Warnings = new List<string> { response.ErrorMessage ?? "Unknown error" }
                };
            }

            // Extract code from response
            var suggestedCode = _diffGenerator.ExtractCodeFromSuggestion(response.Content);

            // Generate diff if we have code
            string? diffPatch = null;
            if (!string.IsNullOrEmpty(suggestedCode))
            {
                diffPatch = _diffGenerator.GenerateDiffPatch(sourceCode, suggestedCode);
            }

            // Run safety check
            var safetyCheck = _safetyFilter.CheckSafety(response.Content);

            // Calculate confidence based on response quality
            var confidence = CalculateConfidence(response, safetyCheck);

            return new LLMSuggestion
            {
                IssueId = issue.Id,
                Suggestion = response.Content,
                ProposedFix = suggestedCode,
                DiffPatch = diffPatch,
                Confidence = confidence,
                SafetyCheckPassed = safetyCheck.IsSafe,
                Warnings = safetyCheck.Warnings
            };
        }
        catch (Exception ex)
        {
            return new LLMSuggestion
            {
                IssueId = issue.Id,
                Suggestion = $"Error generating suggestion: {ex.Message}",
                Confidence = 0,
                SafetyCheckPassed = false,
                Warnings = new List<string> { ex.Message }
            };
        }
    }

    public async Task<List<LLMSuggestion>> GenerateBatchSuggestionsAsync(
        List<AnalysisIssue> issues,
        Dictionary<string, string> sourceCodes,
        CancellationToken cancellationToken = default)
    {
        var suggestions = new List<LLMSuggestion>();
        var semaphore = new SemaphoreSlim(_maxConcurrency);

        var tasks = issues.Select(async issue =>
        {
            await semaphore.WaitAsync(cancellationToken);
            try
            {
                var sourceCode = sourceCodes.GetValueOrDefault(issue.Id, "");
                return await GenerateSuggestionAsync(issue, sourceCode, cancellationToken);
            }
            finally
            {
                semaphore.Release();
            }
        });

        var results = await Task.WhenAll(tasks);
        return results.ToList();
    }

    private float CalculateConfidence(LLMResponse response, SafetyCheckResult safetyCheck)
    {
        float confidence = 0.85f; // Base confidence

        // Adjust based on response length (too short or too long reduces confidence)
        var responseLength = response.Content.Length;
        if (responseLength < 100)
            confidence -= 0.2f;
        else if (responseLength > 3000)
            confidence -= 0.1f;

        // Adjust based on safety check
        if (!safetyCheck.IsSafe)
            confidence -= 0.3f;
        else if (safetyCheck.Warnings.Count > 0)
            confidence -= 0.1f * safetyCheck.Warnings.Count;

        // Adjust based on whether code was extracted
        if (response.Content.Contains("```"))
            confidence += 0.05f;

        return Math.Max(0, Math.Min(1, confidence));
    }
}