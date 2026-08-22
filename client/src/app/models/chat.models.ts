export type ChatRole = 'system' | 'user' | 'assistant';

export interface ChatMessage {
  role: ChatRole;
  content: string;
  /** Client-side only: true while an assistant reply is still streaming in. */
  pending?: boolean;
  /** Client-side only: set if this message failed to send/stream. */
  error?: boolean;
}

export interface ChatConfig {
  provider: string;
  model: string;
  systemPrompt: string;
}
