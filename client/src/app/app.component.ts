import { Component, ElementRef, OnInit, ViewChild, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ChatService } from './services/chat.service';
import { ChatConfig, ChatMessage } from './models/chat.models';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './app.component.html',
  styleUrl: './app.component.css'
})
export class AppComponent implements OnInit {
  @ViewChild('scrollAnchor') private scrollAnchor?: ElementRef<HTMLDivElement>;
  @ViewChild('promptInput') private promptInput?: ElementRef<HTMLTextAreaElement>;

  config = signal<ChatConfig | null>(null);
  configError = signal<string | null>(null);

  messages = signal<ChatMessage[]>([]);
  draft = '';
  isStreaming = signal(false);

  private abortController: AbortController | null = null;

  constructor(private readonly chat: ChatService) {}

  async ngOnInit(): Promise<void> {
    try {
      const cfg = await this.chat.getConfig();
      this.config.set(cfg);
    } catch (err) {
      this.configError.set(
        err instanceof Error
          ? `${err.message}. Is the ChatApp.Api server running on the expected port?`
          : 'Could not reach the chat API.'
      );
    }
  }

  get windowTitle(): string {
    const cfg = this.config();
    return cfg ? `chatapp — ${cfg.provider.toLowerCase()}:${cfg.model}` : 'chatapp — connecting…';
  }

  async send(): Promise<void> {
    const text = this.draft.trim();
    if (!text || this.isStreaming()) return;

    this.draft = '';
    this.resizeTextarea();

    const userMessage: ChatMessage = { role: 'user', content: text };
    const assistantMessage: ChatMessage = { role: 'assistant', content: '', pending: true };

    this.messages.update((msgs) => [...msgs, userMessage, assistantMessage]);
    this.isStreaming.set(true);
    this.scrollToBottom();

    this.abortController = new AbortController();

    try {
      await this.chat.streamChat(
        this.messages().filter((m) => m !== assistantMessage),
        (token) => {
          this.messages.update((msgs) =>
            msgs.map((m) => (m === assistantMessage ? { ...m, content: m.content + token } : m))
          );
          this.scrollToBottom();
        },
        this.abortController.signal
      );
    } catch (err) {
      const message = err instanceof Error ? err.message : 'Something went wrong contacting the model.';
      this.messages.update((msgs) =>
        msgs.map((m) =>
          m === assistantMessage ? { ...m, content: message, error: true, pending: false } : m
        )
      );
    } finally {
      this.messages.update((msgs) =>
        msgs.map((m) => (m === assistantMessage ? { ...m, pending: false } : m))
      );
      this.isStreaming.set(false);
      this.abortController = null;
      this.scrollToBottom();
      this.promptInput?.nativeElement.focus();
    }
  }

  stop(): void {
    this.abortController?.abort();
  }

  reset(): void {
    if (this.isStreaming()) this.stop();
    this.messages.set([]);
  }

  onEnter(event: KeyboardEvent): void {
    if (event.key === 'Enter' && !event.shiftKey) {
      event.preventDefault();
      void this.send();
    }
  }

  resizeTextarea(): void {
    const el = this.promptInput?.nativeElement;
    if (!el) return;
    el.style.height = 'auto';
    el.style.height = `${Math.min(el.scrollHeight, 160)}px`;
  }

  private scrollToBottom(): void {
    queueMicrotask(() => {
      this.scrollAnchor?.nativeElement.scrollIntoView({ behavior: 'smooth', block: 'end' });
    });
  }
}
