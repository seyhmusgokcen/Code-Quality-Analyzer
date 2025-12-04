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

public class AzureOpenAIClient : ILLMClient, IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly string _endpoint;
    private readonly string _apiKey;
    private readonly string _deploymentName;
    private readonly string _apiVersion;

    public string ProviderName => "Azure OpenAI";

    public AzureOpenAIClient(
        string endpoint,
        string apiKey,
        string deploymentName,
        string apiVersion = "2024-02-01")
    {
        _endpoint = endpoint ?? throw new ArgumentNullException(nameof(endpoint));
        _apiKey = apiKey ?? throw new ArgumentNullException(nameof(apiKey));
        _deploymentName = deploymentName ?? throw new ArgumentNullException(nameof(deploymentName));
        _apiVersion = apiVersion;

        _httpClient = new HttpClient
        {
            BaseAddress = new Uri(_endpoint),
            Timeout = TimeSpan.FromMinutes(2)
        };

        _httpClient.DefaultRequestHeaders.Add("api-key", _apiKey);
        _httpClient.DefaultRequestHeaders.Accept.Add(
            new MediaTypeWithQualityHeaderValue("application/json"));
    }

    public async Task<LLMResponse> GenerateCompletionAsync(LLMRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var payload = new AzureOpenAIRequestPayload
            {
                Messages = new[]
                {
                    new AzureOpenAIMessage { Role = "system", Content = request.SystemPrompt },
                    new AzureOpenAIMessage { Role = "user", Content = request.UserPrompt }
                },
                Temperature = request.Temperature,
                MaxTokens = request.MaxTokens,
                TopP = 1.0,
                FrequencyPenalty = 0.0,
                PresencePenalty = 0.0,
                Stream = false
            };

            var jsonContent = JsonSerializer.Serialize(payload, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
            });

            var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

            var url = $"/openai/deployments/{_deploymentName}/chat/completions?api-version={_apiVersion}";
            var response = await _httpClient.PostAsync(url, content, cancellationToken);

            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorResponse = TryParseAzureErrorResponse(responseContent);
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

            var azureResponse = JsonSerializer.Deserialize<AzureOpenAIResponsePayload>(
                responseContent,
                new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower });

            if (azureResponse?.Choices == null || azureResponse.Choices.Length == 0)
            {
                return new LLMResponse
                {
                    Content = "",
                    Success = false,
                    ErrorMessage = "No choices returned from Azure API"
                };
            }

            var messageContent = azureResponse.Choices[0].Message.Content ?? "";
            var tokensUsed = azureResponse.Usage?.TotalTokens ?? 0;

            return new LLMResponse
            {
                Content = messageContent,
                TokensUsed = tokensUsed,
                Model = _deploymentName,
                Success = true,
                Metadata = new Dictionary<string, object>
                {
                    ["Id"] = azureResponse.Id ?? "",
                    ["PromptTokens"] = azureResponse.Usage?.PromptTokens ?? 0,
                    ["CompletionTokens"] = azureResponse.Usage?.CompletionTokens ?? 0,
                    ["FinishReason"] = azureResponse.Choices[0].FinishReason ?? "",
                    ["Deployment"] = _deploymentName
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

    private string? TryParseAzureErrorResponse(string responseContent)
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