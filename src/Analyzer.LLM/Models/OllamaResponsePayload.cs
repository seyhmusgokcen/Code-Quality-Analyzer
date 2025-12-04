namespace Analyzer.LLM.Models;

internal class OllamaResponsePayload
{
    public string? Model { get; set; }
    public string? Response { get; set; }
    public bool Done { get; set; }
    public long TotalDuration { get; set; }
    public long LoadDuration { get; set; }
    public int PromptEvalCount { get; set; }
    public int EvalCount { get; set; }
}
