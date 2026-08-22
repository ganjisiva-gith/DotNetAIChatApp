using System.ClientModel;
using Azure.AI.OpenAI;
using ChatApp.Models;
using Microsoft.Extensions.AI;

namespace ChatApp.Services;

/// <summary>
/// Builds an <see cref="IChatClient"/> for whichever provider is selected in configuration.
/// This is the only place that needs to change if you add a new provider.
/// </summary>
public static class ChatClientFactory
{
    public static IChatClient Create(ChatSettings settings)
    {
        IChatClient baseClient = settings.Provider.Trim().ToLowerInvariant() switch
        {
            "openai" => CreateOpenAIClient(settings),
            "azureopenai" => CreateAzureOpenAIClient(settings),
            "ollama" => CreateOllamaClient(settings),
            _ => throw new NotSupportedException(
                $"Unknown provider '{settings.Provider}'. Use 'OpenAI', 'AzureOpenAI', or 'Ollama'.")
        };

        // ChatClientBuilder lets you layer in cross-cutting behavior
        // (function/tool-calling support, logging, caching, etc.) around any provider.
        return new ChatClientBuilder(baseClient)
            .UseFunctionInvocation()
            .Build();
    }

    private static IChatClient CreateOpenAIClient(ChatSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            throw new InvalidOperationException(
                "ChatSettings:ApiKey is required for the OpenAI provider. " +
                "Set it via user-secrets or the OPENAI_API_KEY environment variable.");
        }

        var client = new OpenAI.OpenAIClient(settings.ApiKey);
        return client.GetChatClient(settings.Model).AsChatClient();
    }

    private static IChatClient CreateAzureOpenAIClient(ChatSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.Endpoint))
        {
            throw new InvalidOperationException(
                "ChatSettings:Endpoint (your Azure OpenAI resource URL) is required for the AzureOpenAI provider.");
        }

        if (string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            throw new InvalidOperationException(
                "ChatSettings:ApiKey is required for the AzureOpenAI provider.");
        }

        var client = new AzureOpenAIClient(
            new Uri(settings.Endpoint),
            new ApiKeyCredential(settings.ApiKey));

        // For Azure, "Model" should be the *deployment name* you created in Azure AI Foundry / Studio.
        return client.GetChatClient(settings.Model).AsChatClient();
    }

    private static IChatClient CreateOllamaClient(ChatSettings settings)
    {
        var endpoint = string.IsNullOrWhiteSpace(settings.Endpoint)
            ? "http://localhost:11434"
            : settings.Endpoint;

        // Requires a local Ollama install (https://ollama.com) with the model already pulled,
        // e.g.: `ollama pull llama3.1`
        return new OllamaChatClient(new Uri(endpoint), settings.Model);
    }
}
