using System.Text.Json;
using ChatApp.Api.Models;
using ChatApp.Api.Services;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// Configuration & DI
// ---------------------------------------------------------------------------
builder.Services.Configure<ChatSettings>(builder.Configuration.GetSection("ChatSettings"));

builder.Services.AddSingleton(sp =>
{
    var settings = sp.GetRequiredService<IOptions<ChatSettings>>().Value;
    return ChatClientFactory.Create(settings);
});

const string CorsPolicy = "AngularClient";
builder.Services.AddCors(options =>
{
    options.AddPolicy(CorsPolicy, policy =>
    {
        var allowedOrigin = builder.Configuration["ChatSettings:AllowedOrigin"] ?? "http://localhost:4200";
        policy.WithOrigins(allowedOrigin)
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

app.UseCors(CorsPolicy);

// ---------------------------------------------------------------------------
// GET /api/chat/config — lets the Angular UI show provider/model + greet with
// the configured system prompt.
// ---------------------------------------------------------------------------
app.MapGet("/api/chat/config", (IOptions<ChatSettings> settingsOptions) =>
{
    var settings = settingsOptions.Value;
    return Results.Ok(new ChatConfigResponse
    {
        Provider = settings.Provider,
        Model = settings.Model,
        SystemPrompt = settings.SystemPrompt
    });
});

// ---------------------------------------------------------------------------
// POST /api/chat/stream — streams the assistant's reply as Server-Sent Events.
// The client sends the *entire* running conversation each turn (stateless
// server, simplest to reason about and to scale horizontally).
// ---------------------------------------------------------------------------
app.MapPost("/api/chat/stream", async (
    ChatRequest request,
    IChatClient chatClient,
    IOptions<ChatSettings> settingsOptions,
    HttpResponse response,
    CancellationToken cancellationToken) =>
{
    var settings = settingsOptions.Value;

    response.Headers.ContentType = "text/event-stream";
    response.Headers.CacheControl = "no-cache";
    response.Headers.Append("X-Accel-Buffering", "no"); // disable proxy buffering, if any

    var history = new List<ChatMessage>();

    // Prepend the system prompt if the client didn't already include one.
    if (request.Messages.Count == 0 || !request.Messages[0].Role.Equals("system", StringComparison.OrdinalIgnoreCase))
    {
        history.Add(new ChatMessage(ChatRole.System, settings.SystemPrompt));
    }

    foreach (var m in request.Messages)
    {
        var role = m.Role.ToLowerInvariant() switch
        {
            "system" => ChatRole.System,
            "assistant" => ChatRole.Assistant,
            _ => ChatRole.User
        };
        history.Add(new ChatMessage(role, m.Content));
    }

    var options = new ChatOptions { Temperature = (float)(request.Temperature ?? settings.Temperature) };

    try
    {
        await foreach (var update in chatClient.GetStreamingResponseAsync(history, options, cancellationToken))
        {
            if (string.IsNullOrEmpty(update.Text)) continue;

            var payload = JsonSerializer.Serialize(new { text = update.Text });
            await response.WriteAsync($"data: {payload}\n\n", cancellationToken);
            await response.Body.FlushAsync(cancellationToken);
        }

        await response.WriteAsync("event: done\ndata: {}\n\n", cancellationToken);
        await response.Body.FlushAsync(cancellationToken);
    }
    catch (OperationCanceledException)
    {
        // Client disconnected/aborted — nothing to do.
    }
    catch (Exception ex)
    {
        var payload = JsonSerializer.Serialize(new { error = ex.Message });
        await response.WriteAsync($"event: error\ndata: {payload}\n\n", cancellationToken);
        await response.Body.FlushAsync(cancellationToken);
    }
});

app.MapGet("/", () => Results.Ok(new { status = "ChatApp.Api is running" }));

app.Run();
