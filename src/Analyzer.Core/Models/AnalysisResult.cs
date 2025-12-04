using System;
using System.Collections.Generic;

namespace Analyzer.Core.Models;

public sealed class AnalysisResult
{
    public required AnalysisContext Context { get; init; }
    public required List<AnalysisIssue> Issues { get; init; }
    public required AnalysisStatistics Statistics { get; init; }
    public DateTime CompletedTime { get; init; } = DateTime.UtcNow;
    public TimeSpan Duration => CompletedTime - Context.StartTime;
}