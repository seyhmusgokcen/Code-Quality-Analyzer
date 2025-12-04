namespace Analyzer.LLM.Models;

internal class AzureOpenAIMessage
{
    public required string Role { get; set; }
    public required string Content { get; set; }
}