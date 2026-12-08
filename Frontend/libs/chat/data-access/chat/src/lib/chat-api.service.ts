import {
  ChatConversation,
  ChatConversationPage,
  ChatPage,
  ChatReply,
} from './chat.models';

/**
 * The backend of the chat, provided by the application that hosts it: the conversations of the current user and the
 * questions asked to the assistant.
 */
export abstract class ChatApiService {
  /**
   * Searches the conversations of the current user, most recently updated first.
   *
   * @param search A text the titles contain, or `null` for every conversation.
   * @param page The page to return.
   * @returns The page of conversations found.
   */
  public abstract searchConversations(
    search: string | null,
    page: ChatPage,
  ): Promise<ChatConversationPage>;

  /**
   * Reads a conversation of the current user with its messages.
   *
   * @param conversationId The conversation.
   * @returns The conversation; rejects when it does not exist.
   */
  public abstract getConversation(
    conversationId: string,
  ): Promise<ChatConversation>;

  /**
   * Starts a conversation with a first question, and waits for the answer or for the cost to confirm.
   *
   * @param question The question.
   * @param confirmedAgentRequestId The paused request of the same question whose cost the user confirmed, or `null`.
   * @returns The new conversation's question and answer, or the cost to confirm, with no conversation started.
   */
  public abstract startConversation(
    question: string,
    confirmedAgentRequestId: string | null,
  ): Promise<ChatReply>;

  /**
   * Asks a question in a conversation, and waits for the answer or for the cost to confirm.
   *
   * @param conversationId The conversation.
   * @param question The question.
   * @param confirmedAgentRequestId The paused request of the same question whose cost the user confirmed, or `null`.
   * @returns The question and its answer, or the cost to confirm.
   */
  public abstract askQuestion(
    conversationId: string,
    question: string,
    confirmedAgentRequestId: string | null,
  ): Promise<ChatReply>;

  /**
   * Deletes a conversation of the current user with its messages.
   *
   * @param conversationId The conversation.
   * @returns Resolves when the conversation is deleted.
   */
  public abstract deleteConversation(conversationId: string): Promise<void>;
}
