namespace ChatApp.Api.Models;

/// <summary>
/// Strongly typed configuration bound from the "ChatSettings" section of
/// appsettings.json / user secrets / environment variables.
/// </summary>
public class ChatSettings
{
    /// <summary>One of: "OpenAI", "AzureOpenAI", "Ollama".</summary>
    public string Provider { get; set; } = "OpenAI";

    /// <summary>Model name (OpenAI/Ollama) or deployment name (Azure).</summary>
    public string Model { get; set; } = "gpt-4o-mini";

    /// <summary>API key for OpenAI or Azure OpenAI. Not needed for Ollama.</summary>
    public string? ApiKey { get; set; }

    /// <summary>Required for AzureOpenAI (resource endpoint). Optional override for Ollama.</summary>
    public string? Endpoint { get; set; }

    /// <summary>Default persona/instructions sent as the system message.</summary>
    public string SystemPrompt { get; set; } = "You are a helpful, friendly AI assistant.";

    /// <summary>Default sampling temperature (0.0 - 2.0).</summary>
    public double Temperature { get; set; } = 0.7;

    /// <summary>Origin the Angular dev server runs on, allowed via CORS.</summary>
    public string AllowedOrigin { get; set; } = "http://localhost:4200";
}
