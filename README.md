# .NET AI Chat App — Angular UI + ASP.NET Core API

An interactive AI chat application with a real **Angular** front end talking to an **ASP.NET Core Web API** back end, which uses **[Microsoft.Extensions.AI](https://learn.microsoft.com/dotnet/ai/ai-extensions)** — Microsoft's provider-agnostic abstraction for LLMs. Swap between **OpenAI**, **Azure OpenAI**, or a **local Ollama model** by changing one config value on the server — no frontend or backend code changes required.

The UI carries the app's console lineage into the browser: a terminal-style title bar, log-style message stream, and a command-line input row — rather than a generic chat-bubble template.

## Architecture

```
Angular (client, :4200)  ──HTTP/SSE──▶  ASP.NET Core Web API (server, :5080)  ──▶  OpenAI / Azure OpenAI / Ollama
```

- The Angular app sends the whole conversation to the API on every turn (stateless server — simple to reason about, easy to scale).
- The API streams the assistant's reply back as **Server-Sent Events** so tokens appear in the UI as they're generated.
- A standalone **console version** of the same idea is also included under `src/ChatApp` if you just want a terminal chat client without the web UI.

## Project structure

```
DotNetAIChatApp/
├── DotNetAIChatApp.sln
├── README.md
├── .gitignore
├── server/
│   └── ChatApp.Api/                          # ASP.NET Core Web API
│       ├── ChatApp.Api.csproj
│       ├── Program.cs                        # Minimal API: /api/chat/config, /api/chat/stream (SSE)
│       ├── appsettings.json                   # Default (non-secret) config
│       ├── appsettings.Development.json.example
│       ├── Models/
│       │   ├── ChatSettings.cs
│       │   └── Dtos.cs
│       ├── Services/
│       │   └── ChatClientFactory.cs           # Builds the right IChatClient per provider
│       └── Properties/
│           └── launchSettings.json            # Fixed to http://localhost:5080
├── client/
│   └── ChatApp Angular workspace
│       ├── package.json / angular.json / tsconfig*.json
│       └── src/
│           ├── index.html
│           ├── main.ts
│           ├── styles.css
│           ├── environments/
│           │   ├── environment.ts             # apiBaseUrl for local dev
│           │   └── environment.development.ts # apiBaseUrl for a deployed API
│           └── app/
│               ├── app.component.ts/html/css  # Chat UI
│               ├── models/chat.models.ts
│               └── services/chat.service.ts   # Talks to the API, parses the SSE stream
└── src/
    └── ChatApp/                               # Optional: original console chat client
```

---

## Prerequisites

1. **.NET 8 SDK** or later — [download](https://dotnet.microsoft.com/download). Verify:
   ```bash
   dotnet --version
   ```
2. **Node.js 18.19+ and npm** — [download](https://nodejs.org). Verify:
   ```bash
   node --version
   npm --version
   ```
   (Angular CLI itself doesn't need a separate global install — it's installed as a project dependency and run via `npx ng` or the `npm start` script.)
3. **An LLM provider**, pick one:
   - **OpenAI** — an API key from [platform.openai.com](https://platform.openai.com/api-keys)
   - **Azure OpenAI** — a deployed model in [Azure AI Foundry](https://ai.azure.com), plus its endpoint URL and key
   - **Ollama (free, local, no API key)** — install from [ollama.com](https://ollama.com), then:
     ```bash
     ollama pull llama3.1
     ```

---

## Step-by-step setup

### 1. Unzip the solution

Extract the archive so you have the `DotNetAIChatApp/` folder locally, then open **two terminals** in that folder — one for the API, one for the Angular app.

### 2. Configure and run the backend (Terminal 1)

```bash
cd DotNetAIChatApp/server/ChatApp.Api
dotnet restore
```

> **Note:** This project references preview packages (`Microsoft.Extensions.AI*`), since the library is under active development. If `dotnet restore` can't find the pinned version, run `dotnet add package Microsoft.Extensions.AI --prerelease` (and the same for `Microsoft.Extensions.AI.OpenAI` / `Microsoft.Extensions.AI.Ollama`) to pull the latest preview.

Pick **one** provider:

**Option A — OpenAI**
```bash
dotnet user-secrets init
dotnet user-secrets set "ChatSettings:ApiKey" "sk-your-key-here"
```

**Option B — Azure OpenAI**
```bash
dotnet user-secrets init
dotnet user-secrets set "ChatSettings:ApiKey" "your-azure-openai-key"
dotnet user-secrets set "ChatSettings:Endpoint" "https://your-resource-name.openai.azure.com/"
dotnet user-secrets set "ChatSettings:Provider" "AzureOpenAI"
dotnet user-secrets set "ChatSettings:Model" "your-deployment-name"
```

**Option C — Ollama (no key needed)**
```bash
cp appsettings.Development.json.example appsettings.Development.json
```
Make sure Ollama is running and you've pulled the model referenced in that file (`ollama pull llama3.1`).

Then run the API:
```bash
dotnet run
```
You should see it start listening on `http://localhost:5080`. Leave this terminal running.

### 3. Install and run the frontend (Terminal 2)

```bash
cd DotNetAIChatApp/client
npm install
npm start
```

This starts the Angular dev server at `http://localhost:4200` and proxies chat requests directly to `http://localhost:5080` (configured in `src/environments/environment.ts`). Open that URL in your browser — you'll see the chat window, with the title bar showing the connected provider and model.

### 4. Chat!

Type a message and press **Enter** (Shift+Enter for a new line). The assistant's reply streams in live. Use:

- **stop** — cancel a reply mid-stream
- **reset** — clear the conversation and start fresh

---

## Configuration reference (server)

All settings live under `ChatSettings` in `server/ChatApp.Api/appsettings.json`, resolved in this priority order (highest wins): environment variables → user secrets → `appsettings.Development.json` → `appsettings.json`.

| Key             | Description                                                          | Required for                |
|-----------------|------------------------------------------------------------------------|-------------------------------|
| `Provider`      | `OpenAI`, `AzureOpenAI`, or `Ollama`                                   | Always                        |
| `Model`         | Model name (OpenAI/Ollama) or deployment name (Azure)                 | Always                        |
| `ApiKey`        | Secret API key                                                        | OpenAI, AzureOpenAI           |
| `Endpoint`      | Resource URL (Azure) or local server URL (Ollama, defaults to `http://localhost:11434`) | AzureOpenAI, optional for Ollama |
| `SystemPrompt`  | Persona/instructions sent as the first message of every conversation  | Optional (has a default)      |
| `Temperature`   | Sampling randomness, `0.0`–`2.0`                                       | Optional (defaults to 0.7)    |
| `AllowedOrigin` | CORS origin allowed to call the API                                   | Defaults to `http://localhost:4200` |

## Configuration reference (client)

| File | Purpose |
|---|---|
| `src/environments/environment.ts` | `apiBaseUrl` used by `ng serve` (development) — defaults to `http://localhost:5080` |
| `src/environments/environment.development.ts` | Example values for a deployed API — update `apiBaseUrl` before building for production |

---

## How it works

**Backend**
- **`Models/ChatSettings.cs`** — config-bound settings; **`Models/Dtos.cs`** — request/response shapes for the API.
- **`Services/ChatClientFactory.cs`** — the only file that knows about specific SDKs (`OpenAI`, `Azure.AI.OpenAI`, `Ollama`). Returns one unified `IChatClient` from `Microsoft.Extensions.AI`.
- **`Program.cs`** — minimal API with two endpoints:
  - `GET /api/chat/config` — returns provider/model/system prompt for the UI header.
  - `POST /api/chat/stream` — accepts the full message list, calls `chatClient.GetStreamingResponseAsync(...)`, and writes each token to the response as a Server-Sent Event (`data: {"text": "..."}\n\n`), finishing with an `event: done` frame (or `event: error` on failure).

**Frontend**
- **`services/chat.service.ts`** — calls `/api/chat/config` on load, and for each message uses `fetch()` + `ReadableStream` to read the SSE response chunk-by-chunk, parsing `data:`/`event:` frames and invoking a callback per token (Angular's `HttpClient` doesn't stream a POST body well, so raw `fetch` is used here).
- **`app.component.ts`** — holds the conversation as an Angular **signal**, appends a "pending" assistant message before sending, and updates it token-by-token as the service reports them in, so the UI re-renders live as text streams in.

Because everything funnels through `IChatClient` on the backend, adding a new provider only means adding a case to `ChatClientFactory` — neither `Program.cs` nor a single line of Angular code has to change.

---

## Extending this app

- **Auth:** add ASP.NET Core Identity or an OIDC provider in front of the API if this will be exposed beyond localhost.
- **Persistence:** store conversations per user in a database instead of resending full history from the client each turn.
- **Tool calling:** the server's `IChatClient` is already wrapped with `.UseFunctionInvocation()` — pass C# methods as `AIFunction`s via `ChatOptions.Tools` so the model can call into your own code (e.g. "look up an order," "check the weather").
- **Multiple personas:** expose a dropdown in the UI that changes `SystemPrompt` per session.
- **Deployment:** `dotnet publish` the API and `ng build` the client (update `environment.development.ts`'s `apiBaseUrl` first), then host the Angular `dist/` output as static files (e.g. behind the API itself, Nginx, or a static host) and the API on any ASP.NET Core-compatible host.

---

## Troubleshooting

| Problem | Fix |
|---|---|
| Angular UI shows a config error banner | Confirm the API is running (`dotnet run` in `server/ChatApp.Api`) and reachable at the URL in `environment.ts` (default `http://localhost:5080`). |
| Browser console shows a CORS error | Make sure `ChatSettings:AllowedOrigin` in the API's config matches the Angular dev server's origin (`http://localhost:4200` by default). |
| `dotnet restore` can't find a package version | The `Microsoft.Extensions.AI*` packages are frequently-updated previews. Run `dotnet add package <name> --prerelease` in `server/ChatApp.Api`. |
| `npm install` fails or is very slow | Confirm Node 18.19+ is installed and you have network access to the npm registry; delete `client/node_modules` and retry if a previous install was interrupted. |
| `Failed to initialize the chat client: ChatSettings:ApiKey is required...` | You haven't set the API key for your chosen provider — see Step 2, Options A/B. |
| Connecting to Ollama fails | Confirm Ollama is running and you pulled the model named in `appsettings.Development.json` (`ollama pull llama3.1`). |
| Azure OpenAI returns a 404 | `Model` must be your **deployment name** in Azure AI Foundry, not a generic model family name. |
| Streaming stops abruptly / "stop" doesn't do anything visible | This is expected — `stop` aborts the fetch immediately; the partial reply already streamed in stays in the conversation. |

---

## License

Provided as a starting-point sample — use, modify, and extend freely for your own projects.
