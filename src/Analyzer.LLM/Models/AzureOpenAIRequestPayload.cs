namespace Analyzer.LLM.Models;

internal class AzureOpenAIRequestPayload
{
    public required AzureOpenAIMessage[] Messages { get; set; }
    public double Temperature { get; set; }
    public int MaxTokens { get; set; }
    public double TopP { get; set; }
    public double FrequencyPenalty { get; set; }
    public double PresencePenalty { get; set; }
    public bool Stream { get; set; }
}