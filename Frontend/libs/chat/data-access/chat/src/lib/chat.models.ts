/**
 * Who wrote a message of a conversation: the user, or the assistant answering.
 */
export const CHAT_MESSAGE_ROLES = ['User', 'Assistant'] as const;
export type ChatMessageRole = (typeof CHAT_MESSAGE_ROLES)[number];

/**
 * A document an answer cites.
 */
export interface ChatCitation {
  documentId: string;
  documentName: string;
}

/**
 * A message of a conversation. An answer is markdown citing documents with `[[document id]]` markers; a hidden answer
 * used documents the user can no longer read, and has no content.
 */
export interface ChatMessage {
  id: string;
  role: ChatMessageRole;
  content: string | null;
  hidden: boolean;
  citations: readonly ChatCitation[];
  createdAt: string;
}

/**
 * A conversation as listed: its title and dates, without its messages.
 */
export interface ChatConversationSummary {
  id: string;
  title: string;
  createdAt: string;
  updatedAt: string;
}

/**
 * A conversation with its messages, in the order they were written, and the model it continues with: its own while the
 * user can use it, or else the default model; `null` when the user can use no model.
 */
export interface ChatConversation extends ChatConversationSummary {
  modelId: string | null;
  messages: readonly ChatMessage[];
}

/**
 * A question and its answer, added to a new or an existing conversation, with the model that answered.
 */
export interface ChatTurn {
  conversationId: string;
  title: string;
  modelId: string;
  question: ChatMessage;
  answer: ChatMessage;
}

/**
 * Which conversations of a search to return: how many to skip and how many to return.
 */
export interface ChatPage {
  offset: number;
  limit: number;
}

/**
 * One page of the conversations found by a search, most recently updated first.
 */
export interface ChatConversationPage {
  items: readonly ChatConversationSummary[];
  totalCount: number;
  offset: number;
  limit: number;
}

/**
 * Why the assistant asks to confirm the cost of a question before going on: the question requires going through many
 * documents, or the answer needs more work than a question may use without confirmation.
 */
export const CHAT_CONFIRMATION_REASONS = [
  'ExpensiveRequest',
  'TokenBudgetReached',
] as const;
export type ChatConfirmationReason = (typeof CHAT_CONFIRMATION_REASONS)[number];

/**
 * A question the assistant paused on until the user confirms its cost, estimated in US dollars: what it spent so far,
 * and the most the whole answer can cost once confirmed.
 */
export interface ChatCostConfirmation {
  agentRequestId: string;
  reason: ChatConfirmationReason;
  spentCostUsd: number;
  estimatedCostUsd: number;
}

/**
 * What the backend replies to a question: the new turn, or the cost to confirm before the assistant goes on.
 */
export type ChatReply =
  | { kind: 'answered'; turn: ChatTurn }
  | { kind: 'confirmationRequired'; confirmation: ChatCostConfirmation };

/**
 * What asking a question produced: the conversation it was answered in, or the cost to confirm before the assistant
 * goes on.
 */
export type ChatAskOutcome =
  | { kind: 'answered'; conversationId: string }
  | { kind: 'confirmationRequired'; confirmation: ChatCostConfirmation };

/**
 * The providers that serve the models of the assistant.
 */
export const CHAT_MODEL_PROVIDERS = ['Anthropic', 'OpenAI', 'Gemini'] as const;
export type ChatModelProvider = (typeof CHAT_MODEL_PROVIDERS)[number];

/**
 * What a model of the assistant is for, from the fastest and cheapest to the most capable.
 */
export const CHAT_MODEL_CATEGORIES = ['Fast', 'Balanced', 'Advanced'] as const;
export type ChatModelCategory = (typeof CHAT_MODEL_CATEGORIES)[number];

/**
 * A model the user can choose to answer their questions; the default one answers new conversations.
 */
export interface ChatModel {
  id: string;
  provider: ChatModelProvider;
  displayName: string;
  category: ChatModelCategory;
  isDefault: boolean;
}
