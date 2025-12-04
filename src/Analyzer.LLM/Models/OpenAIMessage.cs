namespace Analyzer.LLM.Models;

internal class OpenAIMessage
{
    public required string Role { get; set; }
    public required string Content { get; set; }
}
