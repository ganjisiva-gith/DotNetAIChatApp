namespace ChatApp.Api.Models;

/// <summary>A single message as sent by the Angular client.</summary>
public class ChatMessageDto
{
    /// <summary>"system" | "user" | "assistant"</summary>
    public string Role { get; set; } = "user";
    public string Content { get; set; } = string.Empty;
}

/// <summary>Body of POST /api/chat/stream.</summary>
public class ChatRequest
{
    public List<ChatMessageDto> Messages { get; set; } = new();
    public double? Temperature { get; set; }
}

/// <summary>Returned by GET /api/chat/config so the UI can display provider/model info.</summary>
public class ChatConfigResponse
{
    public string Provider { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string SystemPrompt { get; set; } = string.Empty;
}
