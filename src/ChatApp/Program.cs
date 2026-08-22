using System.Text;
using ChatApp.Models;
using ChatApp.Services;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;

// ---------------------------------------------------------------------------
// 1. Load configuration (appsettings.json -> appsettings.Development.json ->
//    user-secrets -> environment variables). Later sources win, so secrets
//    entered via `dotnet user-secrets` or env vars override the checked-in file.
// ---------------------------------------------------------------------------
var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile("appsettings.Development.json", optional: true, reloadOnChange: true)
    .AddUserSecrets(typeof(Program).Assembly, optional: true)
    .AddEnvironmentVariables()
    .Build();

var settings = configuration.GetSection("ChatSettings").Get<ChatSettings>() ?? new ChatSettings();

// ---------------------------------------------------------------------------
// 2. Build the IChatClient for whichever provider is configured.
// ---------------------------------------------------------------------------
IChatClient chatClient;
try
{
    chatClient = ChatClientFactory.Create(settings);
}
catch (Exception ex)
{
    WriteColored($"Failed to initialize the chat client: {ex.Message}", ConsoleColor.Red);
    return;
}

// ---------------------------------------------------------------------------
// 3. Interactive REPL loop with streaming responses and conversation memory.
// ---------------------------------------------------------------------------
var history = new List<ChatMessage>
{
    new(ChatRole.System, settings.SystemPrompt)
};

PrintBanner(settings);

while (true)
{
    WriteColored("\nYou: ", ConsoleColor.Cyan, newLine: false);
    var input = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(input))
        continue;

    switch (input.Trim().ToLowerInvariant())
    {
        case "/exit":
        case "/quit":
            Console.WriteLine("Goodbye!");
            return;
        case "/reset":
            history.RemoveRange(1, history.Count - 1);
            WriteColored("(conversation history cleared)", ConsoleColor.DarkGray);
            continue;
        case "/help":
            PrintHelp();
            continue;
    }

    history.Add(new ChatMessage(ChatRole.User, input));

    WriteColored("AI: ", ConsoleColor.Green, newLine: false);

    var responseText = new StringBuilder();
    var options = new ChatOptions { Temperature = (float)settings.Temperature };

    try
    {
        await foreach (var update in chatClient.GetStreamingResponseAsync(history, options))
        {
            Console.Write(update.Text);
            responseText.Append(update.Text);
        }
    }
    catch (Exception ex)
    {
        WriteColored($"\n[Error contacting the model: {ex.Message}]", ConsoleColor.Red);
        continue;
    }

    Console.WriteLine();
    history.Add(new ChatMessage(ChatRole.Assistant, responseText.ToString()));
}

// ---------------------------------------------------------------------------
// Helpers
// ---------------------------------------------------------------------------
static void PrintBanner(ChatSettings settings)
{
    WriteColored("==================================================", ConsoleColor.Yellow);
    WriteColored(" .NET AI Interactive Chat App", ConsoleColor.Yellow);
    WriteColored($" Provider: {settings.Provider}   Model: {settings.Model}", ConsoleColor.Yellow);
    WriteColored(" Type /help for commands.", ConsoleColor.Yellow);
    WriteColored("==================================================", ConsoleColor.Yellow);
}

static void PrintHelp()
{
    Console.WriteLine("Commands:");
    Console.WriteLine("  /reset   Clear conversation history (keeps the system prompt)");
    Console.WriteLine("  /exit    Quit the app");
    Console.WriteLine("  /help    Show this message");
}

static void WriteColored(string text, ConsoleColor color, bool newLine = true)
{
    Console.ForegroundColor = color;
    if (newLine) Console.WriteLine(text);
    else Console.Write(text);
    Console.ResetColor();
}
