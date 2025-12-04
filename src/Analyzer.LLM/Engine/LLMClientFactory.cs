using System;
using Analyzer.LLM.Clients;

namespace Analyzer.LLM.Engine;

public class LLMClientFactory
{
    public static ILLMClient CreateOpenAIClient(string apiKey, string model = "gpt-4")
    {
        return new OpenAIClient(apiKey, model);
    }

    public static ILLMClient CreateAzureClient(string endpoint, string apiKey, string deploymentName)
    {
        return new AzureOpenAIClient(endpoint, apiKey, deploymentName);
    }

    public static ILLMClient CreateOllamaClient(string model = "codellama", string baseUrl = "http://localhost:11434")
    {
        return new OllamaClient(model, baseUrl);
    }

    public static ILLMClient CreateFromEnvironment()
    {
        // Try OpenAI first
        var openAiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
        if (!string.IsNullOrEmpty(openAiKey))
        {
            var model = Environment.GetEnvironmentVariable("OPENAI_MODEL") ?? "gpt-4";
            return CreateOpenAIClient(openAiKey, model);
        }

        // Try Azure OpenAI
        var azureEndpoint = Environment.GetEnvironmentVariable("AZURE_OPENAI_ENDPOINT");
        var azureKey = Environment.GetEnvironmentVariable("AZURE_OPENAI_KEY");
        var azureDeployment = Environment.GetEnvironmentVariable("AZURE_OPENAI_DEPLOYMENT");

        if (!string.IsNullOrEmpty(azureEndpoint) &&
            !string.IsNullOrEmpty(azureKey) &&
            !string.IsNullOrEmpty(azureDeployment))
        {
            return CreateAzureClient(azureEndpoint, azureKey, azureDeployment);
        }

        // Default to Ollama
        var ollamaModel = Environment.GetEnvironmentVariable("OLLAMA_MODEL") ?? "codellama";
        var ollamaUrl = Environment.GetEnvironmentVariable("OLLAMA_BASE_URL") ?? "http://localhost:11434";
        return CreateOllamaClient(ollamaModel, ollamaUrl);
    }
}