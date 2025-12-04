namespace Analyzer.LLM.Models;

internal class OpenAIRequestPayload
{
    public required string Model { get; set; }
    public required OpenAIMessage[] Messages { get; set; }
    public double Temperature { get; set; }
    public int MaxTokens { get; set; }
    public double TopP { get; set; }
    public double FrequencyPenalty { get; set; }
    public double PresencePenalty { get; set; }
}