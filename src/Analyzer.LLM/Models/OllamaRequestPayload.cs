namespace Analyzer.LLM.Models;

internal class OllamaRequestPayload
{
    public required string Model { get; set; }
    public required string Prompt { get; set; }
    public bool Stream { get; set; }
    public OllamaOptions? Options { get; set; }
}