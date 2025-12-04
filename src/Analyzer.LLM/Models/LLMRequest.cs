using System.Collections.Generic;

public class LLMRequest
{
    public required string SystemPrompt { get; init; }
    public required string UserPrompt { get; init; }
    public double Temperature { get; init; } = 0.7;
    public int MaxTokens { get; init; } = 1000;
    public Dictionary<string, object> Options { get; init; } = new();
}