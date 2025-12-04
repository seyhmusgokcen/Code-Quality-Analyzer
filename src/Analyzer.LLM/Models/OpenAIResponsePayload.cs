namespace Analyzer.LLM.Models;

internal class OpenAIResponsePayload
{
    public string? Id { get; set; }
    public string? Object { get; set; }
    public long Created { get; set; }
    public string? Model { get; set; }
    public OpenAIChoice[]? Choices { get; set; }
    public OpenAIUsage? Usage { get; set; }
}