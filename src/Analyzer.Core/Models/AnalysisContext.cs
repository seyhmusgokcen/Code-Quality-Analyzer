using System;
using System.Collections.Generic;

namespace Analyzer.Core.Models;

public sealed class AnalysisContext
{
    public required string RepositoryPath { get; init; }
    public required List<string> TargetProjects { get; init; }
    public AnalysisOptions Options { get; init; } = new();
    public DateTime StartTime { get; init; } = DateTime.UtcNow;
}