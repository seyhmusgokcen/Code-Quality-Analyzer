namespace Analyzer.Core.Interfaces;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Models;

public interface ILLMSuggestionEngine
{
    Task<LLMSuggestion> GenerateSuggestionAsync(AnalysisIssue issue, string sourceCode, CancellationToken cancellationToken = default);
    Task<List<LLMSuggestion>> GenerateBatchSuggestionsAsync(List<AnalysisIssue> issues, Dictionary<string, string> sourceCodes, CancellationToken cancellationToken = default);
}