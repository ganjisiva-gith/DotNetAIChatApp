import { Injectable } from '@angular/core';
import { environment } from '../../environments/environment';
import { ChatConfig, ChatMessage } from '../models/chat.models';

@Injectable({ providedIn: 'root' })
export class ChatService {
  private readonly baseUrl = environment.apiBaseUrl;

  /** Fetches provider/model/system-prompt info to greet the user with. */
  async getConfig(): Promise<ChatConfig> {
    const res = await fetch(`${this.baseUrl}/api/chat/config`);
    if (!res.ok) {
      throw new Error(`Could not load chat config (HTTP ${res.status})`);
    }
    return res.json();
  }

  /**
   * Sends the running conversation to the API and streams the assistant's
   * reply back token-by-token via Server-Sent Events over a POST request.
   *
   * @param messages   full conversation so far (system + user + assistant turns)
   * @param onToken    called for every chunk of text as it arrives
   * @param signal     optional AbortSignal so the UI can cancel mid-stream
   */
  async streamChat(
    messages: ChatMessage[],
    onToken: (text: string) => void,
    signal?: AbortSignal
  ): Promise<void> {
    const res = await fetch(`${this.baseUrl}/api/chat/stream`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        messages: messages.map((m) => ({ role: m.role, content: m.content }))
      }),
      signal
    });

    if (!res.ok || !res.body) {
      throw new Error(`Chat request failed (HTTP ${res.status})`);
    }

    const reader = res.body.getReader();
    const decoder = new TextDecoder();
    let buffer = '';

    while (true) {
      const { value, done } = await reader.read();
      if (done) break;

      buffer += decoder.decode(value, { stream: true });

      // SSE frames are separated by a blank line.
      const frames = buffer.split('\n\n');
      buffer = frames.pop() ?? '';

      for (const frame of frames) {
        if (!frame.trim()) continue;

        const lines = frame.split('\n');
        const eventLine = lines.find((l) => l.startsWith('event:'));
        const dataLine = lines.find((l) => l.startsWith('data:'));

        const eventType = eventLine ? eventLine.replace('event:', '').trim() : 'message';
        const dataStr = dataLine ? dataLine.replace('data:', '').trim() : '{}';

        if (eventType === 'done') {
          return;
        }

        if (eventType === 'error') {
          const parsed = JSON.parse(dataStr) as { error?: string };
          throw new Error(parsed.error ?? 'Unknown streaming error');
        }

        const parsed = JSON.parse(dataStr) as { text?: string };
        if (parsed.text) {
          onToken(parsed.text);
        }
      }
    }
  }
}
