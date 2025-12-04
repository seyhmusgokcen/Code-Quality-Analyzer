using System;
using System.Collections.Generic;
using System.Text;

namespace Analyzer.LLM.DiffGeneration;

public class DiffPatchGenerator
{
    public string GenerateDiffPatch(string originalCode, string suggestedCode)
    {
        var originalLines = originalCode.Split('\n');
        var suggestedLines = suggestedCode.Split('\n');

        var diff = new StringBuilder();
        diff.AppendLine("--- original");
        diff.AppendLine("+++ suggested");
        diff.AppendLine($"@@ -1,{originalLines.Length} +1,{suggestedLines.Length} @@");

        var maxLines = Math.Max(originalLines.Length, suggestedLines.Length);
        for (int i = 0; i < maxLines; i++)
        {
            var originalLine = i < originalLines.Length ? originalLines[i] : null;
            var suggestedLine = i < suggestedLines.Length ? suggestedLines[i] : null;

            if (originalLine != null && suggestedLine != null)
            {
                if (originalLine != suggestedLine)
                {
                    diff.AppendLine($"-{originalLine}");
                    diff.AppendLine($"+{suggestedLine}");
                }
                else
                {
                    diff.AppendLine($" {originalLine}");
                }
            }
            else if (originalLine != null)
            {
                diff.AppendLine($"-{originalLine}");
            }
            else if (suggestedLine != null)
            {
                diff.AppendLine($"+{suggestedLine}");
            }
        }

        return diff.ToString();
    }

    public string ExtractCodeFromSuggestion(string llmResponse)
    {
        // Extract code blocks from markdown (supports multiple formats)
        var patterns = new[]
        {
            @"```(?:csharp|cs|c#)\s*\n(.*?)\n```",
            @"```\s*\n(.*?)\n```"
        };

        foreach (var pattern in patterns)
        {
            var match = System.Text.RegularExpressions.Regex.Match(
                llmResponse,
                pattern,
                System.Text.RegularExpressions.RegexOptions.Singleline |
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);

            if (match.Success)
            {
                return match.Groups[1].Value.Trim();
            }
        }

        return string.Empty;
    }

    public List<string> ExtractAllCodeBlocks(string llmResponse)
    {
        var codeBlocks = new List<string>();
        var pattern = @"```(?:csharp|cs|c#)?\s*\n(.*?)\n```";

        var matches = System.Text.RegularExpressions.Regex.Matches(
            llmResponse,
            pattern,
            System.Text.RegularExpressions.RegexOptions.Singleline |
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        foreach (System.Text.RegularExpressions.Match match in matches)
        {
            if (match.Success)
            {
                codeBlocks.Add(match.Groups[1].Value.Trim());
            }
        }

        return codeBlocks;
    }
}