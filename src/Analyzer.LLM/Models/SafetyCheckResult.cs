using System.Collections.Generic;
using Analyzer.LLM.Enums;

namespace Analyzer.LLM.Models;

public class SafetyCheckResult
{
    public required bool IsSafe { get; init; }
    public required List<string> Warnings { get; init; }
    public RiskLevel RiskLevel { get; init; }
}
