/**
 * The route parameter holding the identifier of the open conversation.
 */
export const CONVERSATION_ID_PARAM = 'conversationId';

/**
 * The route segments of the chat pages: a new conversation, and an existing one.
 */
export const CHAT_SEGMENTS = {
  chat: 'chat',
  conversation: `chat/:${CONVERSATION_ID_PARAM}`,
} as const;

/**
 * The absolute paths of the chat pages, for links and redirects.
 */
export const CHAT_PATHS = {
  chat: `/${CHAT_SEGMENTS.chat}`,
} as const;

/**
 * The absolute path of the page of a conversation.
 *
 * @param conversationId The identifier of the conversation.
 * @returns The path of the page.
 */
export function conversationPath(conversationId: string): string {
  return `${CHAT_PATHS.chat}/${conversationId}`;
}
