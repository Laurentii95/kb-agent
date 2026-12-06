import {
  ChatConversation,
  ChatConversationPage,
  ChatPage,
  ChatTurn,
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
   * Starts a conversation with a first question, and waits for the answer.
   *
   * @param question The question.
   * @returns The new conversation's question and answer.
   */
  public abstract startConversation(question: string): Promise<ChatTurn>;

  /**
   * Asks a question in a conversation, and waits for the answer.
   *
   * @param conversationId The conversation.
   * @param question The question.
   * @returns The question and its answer.
   */
  public abstract askQuestion(
    conversationId: string,
    question: string,
  ): Promise<ChatTurn>;

  /**
   * Deletes a conversation of the current user with its messages.
   *
   * @param conversationId The conversation.
   * @returns Resolves when the conversation is deleted.
   */
  public abstract deleteConversation(conversationId: string): Promise<void>;
}
