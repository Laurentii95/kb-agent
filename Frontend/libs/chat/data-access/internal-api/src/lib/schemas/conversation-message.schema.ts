import * as z from 'zod';
import { CHAT_MESSAGE_ROLES } from '#kb-agent/chat/data-access/chat';

export const CONVERSATION_CITATION_RESPONSE = z.object({
  documentId: z.uuid(),
  documentName: z.string(),
});

export const CONVERSATION_MESSAGE_RESPONSE = z.object({
  id: z.uuid(),
  role: z.enum(CHAT_MESSAGE_ROLES),
  content: z.string().nullable(),
  hidden: z.boolean(),
  citations: z.array(CONVERSATION_CITATION_RESPONSE),
  createdAt: z.iso.datetime({ offset: true }),
});

export const CONVERSATION_TURN_RESPONSE = z.object({
  conversationId: z.uuid(),
  title: z.string(),
  modelId: z.string(),
  question: CONVERSATION_MESSAGE_RESPONSE,
  answer: CONVERSATION_MESSAGE_RESPONSE,
});
