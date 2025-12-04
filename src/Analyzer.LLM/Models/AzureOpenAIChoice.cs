namespace Analyzer.LLM.Models;

internal class AzureOpenAIChoice
{
    public int Index { get; set; }
    public required AzureOpenAIMessage Message { get; set; }
    public string? FinishReason { get; set; }
}