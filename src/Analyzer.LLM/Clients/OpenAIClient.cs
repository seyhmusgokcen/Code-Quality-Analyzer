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

public class OpenAIClient : ILLMClient, IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly string _model;
    private readonly string _baseUrl;

    public string ProviderName => "OpenAI";

    public OpenAIClient(string apiKey, string model = "gpt-4", string? baseUrl = null)
    {
        _apiKey = apiKey ?? throw new ArgumentNullException(nameof(apiKey));
        _model = model;
        _baseUrl = baseUrl ?? "https://api.openai.com";

        _httpClient = new HttpClient
        {
            BaseAddress = new Uri(_baseUrl),
            Timeout = TimeSpan.FromMinutes(2)
        };

        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    public async Task<LLMResponse> GenerateCompletionAsync(LLMRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var payload = new OpenAIRequestPayload
            {
                Model = _model,
                Messages = new[]
                {
                    new OpenAIMessage { Role = "system", Content = request.SystemPrompt },
                    new OpenAIMessage { Role = "user", Content = request.UserPrompt }
                },
                Temperature = request.Temperature,
                MaxTokens = request.MaxTokens,
                TopP = 1.0,
                FrequencyPenalty = 0.0,
                PresencePenalty = 0.0
            };

            var jsonContent = JsonSerializer.Serialize(payload, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
            });

            var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(
                "/v1/chat/completions",
                content,
                cancellationToken);

            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorResponse = TryParseErrorResponse(responseContent);
                return new LLMResponse
                {
                    Content = "",
                    Success = false,
                    ErrorMessage = errorResponse ?? $"HTTP {response.StatusCode}: {responseContent}",
                    Metadata = new Dictionary<string, object>
                    {
                        ["StatusCode"] = (int)response.StatusCode,
                        ["RawResponse"] = responseContent
                    }
                };
            }

            var openAiResponse = JsonSerializer.Deserialize<OpenAIResponsePayload>(responseContent, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower });

            if (openAiResponse?.Choices == null || openAiResponse.Choices.Length == 0)
            {
                return new LLMResponse
                {
                    Content = "",
                    Success = false,
                    ErrorMessage = "No choices returned from API"
                };
            }

            var messageContent = openAiResponse.Choices[0].Message.Content ?? "";
            var tokensUsed = openAiResponse.Usage?.TotalTokens ?? 0;

            return new LLMResponse
            {
                Content = messageContent,
                TokensUsed = tokensUsed,
                Model = openAiResponse.Model,
                Success = true,
                Metadata = new Dictionary<string, object>
                {
                    ["Id"] = openAiResponse.Id ?? "",
                    ["PromptTokens"] = openAiResponse.Usage?.PromptTokens ?? 0,
                    ["CompletionTokens"] = openAiResponse.Usage?.CompletionTokens ?? 0,
                    ["FinishReason"] = openAiResponse.Choices[0].FinishReason ?? ""
                }
            };
        }
        catch (HttpRequestException ex)
        {
            return new LLMResponse
            {
                Content = "",
                Success = false,
                ErrorMessage = $"HTTP request failed: {ex.Message}"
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

    private string? TryParseErrorResponse(string responseContent)
    {
        try
        {
            var errorDoc = JsonDocument.Parse(responseContent);
            if (errorDoc.RootElement.TryGetProperty("error", out var errorElement))
            {
                if (errorElement.TryGetProperty("message", out var messageElement))
                {
                    return messageElement.GetString();
                }
            }
        }
        catch
        {
            // Ignore parsing errors
        }
        return null;
    }

    public void Dispose()
    {
        _httpClient?.Dispose();
    }
}