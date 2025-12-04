using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Analyzer.LLM.Enums;
using Analyzer.LLM.Models;

namespace Analyzer.LLM.Safety;

public class SafetyFilter
{
    private static readonly HashSet<string> DangerousPatterns = new(StringComparer.OrdinalIgnoreCase)
    {
        // File system dangers
        "rm -rf", "del /f", "format c:", "rmdir /s", "Remove-Item -Recurse -Force",
        
        // Database dangers
        "DROP DATABASE", "DROP TABLE", "TRUNCATE TABLE", "DELETE FROM",
        
        // Code execution
        "eval(", "exec(", "system(", "Process.Start", "Invoke-Expression",
        "__import__", "compile(", "execfile(",
        
        // Shell commands
        "sudo", "cmd.exe", "powershell.exe", "/bin/sh", "/bin/bash"
    };

    private static readonly Regex SqlExecutionPattern = new(@"\bEXEC\s*\(|\bEXECUTE\s*\(", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex UnsafeDeserializationPattern = new(@"BinaryFormatter|ObjectStateFormatter|LosFormatter", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public SafetyCheckResult CheckSafety(string suggestion)
    {
        var warnings = new List<string>();
        var isSafe = true;

        // Check for dangerous operations
        foreach (var pattern in DangerousPatterns)
        {
            if (suggestion.Contains(pattern, StringComparison.OrdinalIgnoreCase))
            {
                warnings.Add($"Potentially dangerous pattern detected: {pattern}");
                isSafe = false;
            }
        }

        // Check for SQL injection patterns
        if (SqlExecutionPattern.IsMatch(suggestion))
        {
            warnings.Add("Dynamic SQL execution pattern detected - review for SQL injection risk");
            isSafe = false;
        }

        // Check for unsafe deserialization
        if (UnsafeDeserializationPattern.IsMatch(suggestion))
        {
            warnings.Add("Unsafe deserialization pattern detected");
            isSafe = false;
        }

        // Check for file system operations (warning only)
        if (suggestion.Contains("File.Delete") || suggestion.Contains("Directory.Delete"))
        {
            warnings.Add("File deletion operation suggested - review carefully");
        }

        // Check for reflection (warning only)
        if (suggestion.Contains("Activator.CreateInstance") || suggestion.Contains("Assembly.Load"))
        {
            warnings.Add("Reflection usage suggested - ensure type safety");
        }

        // Check for unsafe code
        if (suggestion.Contains("unsafe") || suggestion.Contains("fixed"))
        {
            warnings.Add("Unsafe code block suggested - review memory safety");
        }

        return new SafetyCheckResult
        {
            IsSafe = isSafe,
            Warnings = warnings,
            RiskLevel = DetermineRiskLevel(warnings.Count, isSafe)
        };
    }

    private RiskLevel DetermineRiskLevel(int warningCount, bool isSafe)
    {
        if (!isSafe)
            return RiskLevel.High;

        if (warningCount > 2)
            return RiskLevel.Medium;

        if (warningCount > 0)
            return RiskLevel.Low;

        return RiskLevel.None;
    }
}