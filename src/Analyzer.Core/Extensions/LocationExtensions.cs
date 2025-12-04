namespace Analyzer.Core.Extensions;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

public static class LocationExtensions
{
    public static string ToDisplayString(this Location location)
    {
        if (location == Location.None)
            return "Unknown";

        var lineSpan = location.GetLineSpan();
        return $"{lineSpan.Path}:{lineSpan.StartLinePosition.Line + 1}:{lineSpan.StartLinePosition.Character + 1}";
    }

    public static (int startLine, int startColumn, int endLine, int endColumn) GetSpan(this Location location)
    {
        var lineSpan = location.GetLineSpan();
        return (
            lineSpan.StartLinePosition.Line + 1,
            lineSpan.StartLinePosition.Character + 1,
            lineSpan.EndLinePosition.Line + 1,
            lineSpan.EndLinePosition.Character + 1
        );
    }
}