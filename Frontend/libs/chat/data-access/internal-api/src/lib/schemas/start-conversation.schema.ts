import * as z from 'zod';
import { CONVERSATION_TURN_RESPONSE } from './conversation-message.schema';

export const START_CONVERSATION_REQUEST = z.object({
  question: z.string(),
});

export type StartConversationRequest = z.infer<
  typeof START_CONVERSATION_REQUEST
>;

export const START_CONVERSATION_RESPONSE = CONVERSATION_TURN_RESPONSE;

export type StartConversationResponse = z.infer<
  typeof START_CONVERSATION_RESPONSE
>;
