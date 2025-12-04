using System.Collections.Generic;

public class LLMResponse
{
    public required string Content { get; init; }
    public int TokensUsed { get; init; }
    public string? Model { get; init; }
    public bool Success { get; init; }
    public string? ErrorMessage { get; init; }
    public Dictionary<string, object> Metadata { get; init; } = new();
}