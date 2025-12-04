namespace Analyzer.LLM.Models;

internal class AzureOpenAIResponsePayload
{
    public string? Id { get; set; }
    public string? Object { get; set; }
    public long Created { get; set; }
    public string? Model { get; set; }
    public AzureOpenAIChoice[]? Choices { get; set; }
    public AzureOpenAIUsage? Usage { get; set; }
}