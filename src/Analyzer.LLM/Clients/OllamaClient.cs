using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Analyzer.LLM.Models;

namespace Analyzer.LLM.Clients;

public class OllamaClient : ILLMClient, IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly string _baseUrl;
    private readonly string _model;

    public string ProviderName => "Ollama";

    public OllamaClient(string model = "codellama", string? baseUrl = null)
    {
        _model = model ?? throw new ArgumentNullException(nameof(model));
        _baseUrl = baseUrl ?? "http://localhost:11434";

        _httpClient = new HttpClient
        {
            BaseAddress = new Uri(_baseUrl),
            Timeout = TimeSpan.FromMinutes(5) // Ollama can be slower
        };

        _httpClient.DefaultRequestHeaders.Accept.Add(
            new MediaTypeWithQualityHeaderValue("application/json"));
    }

    public async Task<LLMResponse> GenerateCompletionAsync(LLMRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            // Ollama uses a different format - combine system and user prompts
            var fullPrompt = $"{request.SystemPrompt}\n\n{request.UserPrompt}";

            var payload = new OllamaRequestPayload
            {
                Model = _model,
                Prompt = fullPrompt,
                Stream = false,
                Options = new OllamaOptions
                {
                    Temperature = request.Temperature,
                    NumPredict = request.MaxTokens,
                    TopP = 1.0,
                    RepeatPenalty = 1.0
                }
            };

            var jsonContent = JsonSerializer.Serialize(payload, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
            });

            var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync("/api/generate", content, cancellationToken);

            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return new LLMResponse
                {
                    Content = "",
                    Success = false,
                    ErrorMessage = $"HTTP {response.StatusCode}: {responseContent}",
                    Metadata = new Dictionary<string, object>
                    {
                        ["StatusCode"] = (int)response.StatusCode,
                        ["RawResponse"] = responseContent
                    }
                };
            }

            var ollamaResponse = JsonSerializer.Deserialize<OllamaResponsePayload>(
                responseContent,
                new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower });

            if (ollamaResponse == null)
            {
                return new LLMResponse
                {
                    Content = "",
                    Success = false,
                    ErrorMessage = "Failed to parse Ollama response"
                };
            }

            var responseText = ollamaResponse.Response ?? "";
            var tokensUsed = ollamaResponse.PromptEvalCount + ollamaResponse.EvalCount;

            return new LLMResponse
            {
                Content = responseText,
                TokensUsed = tokensUsed,
                Model = ollamaResponse.Model,
                Success = true,
                Metadata = new Dictionary<string, object>
                {
                    ["PromptEvalCount"] = ollamaResponse.PromptEvalCount,
                    ["EvalCount"] = ollamaResponse.EvalCount,
                    ["TotalDuration"] = ollamaResponse.TotalDuration,
                    ["LoadDuration"] = ollamaResponse.LoadDuration,
                    ["Done"] = ollamaResponse.Done
                }
            };
        }
        catch (HttpRequestException ex)
        {
            return new LLMResponse
            {
                Content = "",
                Success = false,
                ErrorMessage = $"HTTP request failed - Is Ollama running? {ex.Message}"
            };
        }
        catch (TaskCanceledException ex)
        {
            return new LLMResponse
            {
                Content = "",
                Success = false,
                ErrorMessage = $"Request timeout: {ex.Message}"
            };
        }
        catch (JsonException ex)
        {
            return new LLMResponse
            {
                Content = "",
                Success = false,
                ErrorMessage = $"JSON parsing error: {ex.Message}"
            };
        }
        catch (Exception ex)
        {
            return new LLMResponse
            {
                Content = "",
                Success = false,
                ErrorMessage = $"Unexpected error: {ex.Message}"
            };
        }
    }

    public void Dispose()
    {
        _httpClient?.Dispose();
    }
}