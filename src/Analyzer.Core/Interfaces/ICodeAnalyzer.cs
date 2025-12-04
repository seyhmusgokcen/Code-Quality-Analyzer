namespace Analyzer.Core.Interfaces;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Analyzer.Core.Enums;
using Models;

public interface ICodeAnalyzer
{
    Task<List<AnalysisIssue>> AnalyzeAsync(AnalysisContext context, CancellationToken cancellationToken = default);
    IssueCategory Category { get; }
    string Name { get; }
}