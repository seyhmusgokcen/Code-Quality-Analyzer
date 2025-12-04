namespace Analyzer.LLM.Models;

internal class OpenAIChoice
{
    public int Index { get; set; }
    public required OpenAIMessage Message { get; set; }
    public string? FinishReason { get; set; }
}
