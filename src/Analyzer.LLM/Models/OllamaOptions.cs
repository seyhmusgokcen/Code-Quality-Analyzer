namespace Analyzer.LLM.Models;

internal class OllamaOptions
{
    public double Temperature { get; set; }
    public int NumPredict { get; set; }
    public double TopP { get; set; }
    public double RepeatPenalty { get; set; }
}