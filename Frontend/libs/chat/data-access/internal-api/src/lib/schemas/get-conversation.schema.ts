import * as z from 'zod';
import { CONVERSATION_MESSAGE_RESPONSE } from './conversation-message.schema';

export const GET_CONVERSATION_RESPONSE = z.object({
  id: z.uuid(),
  title: z.string(),
  createdAt: z.iso.datetime({ offset: true }),
  updatedAt: z.iso.datetime({ offset: true }),
  modelId: z.string().nullable(),
  messages: z.array(CONVERSATION_MESSAGE_RESPONSE),
});

export type GetConversationResponse = z.infer<typeof GET_CONVERSATION_RESPONSE>;
