import * as z from 'zod';
import { AGENT_CONFIRMATION_RESPONSE } from './agent-confirmation.schema';
import { CONVERSATION_TURN_RESPONSE } from './conversation-message.schema';

export const START_CONVERSATION_REQUEST = z.object({
  question: z.string(),
  confirmedAgentRequestId: z.uuid().nullable(),
  modelId: z.string().nullable(),
});

export type StartConversationRequest = z.infer<
  typeof START_CONVERSATION_REQUEST
>;

export const START_CONVERSATION_RESPONSE = CONVERSATION_TURN_RESPONSE;

export type StartConversationResponse = z.infer<
  typeof START_CONVERSATION_RESPONSE
>;

export const START_CONVERSATION_CONFIRMATION_RESPONSE =
  AGENT_CONFIRMATION_RESPONSE;

export type StartConversationConfirmationResponse = z.infer<
  typeof START_CONVERSATION_CONFIRMATION_RESPONSE
>;
