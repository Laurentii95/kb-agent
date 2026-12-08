import * as z from 'zod';
import { AGENT_CONFIRMATION_RESPONSE } from './agent-confirmation.schema';
import { CONVERSATION_TURN_RESPONSE } from './conversation-message.schema';

export const ASK_QUESTION_REQUEST = z.object({
  question: z.string(),
  confirmedAgentRequestId: z.uuid().nullable(),
  modelId: z.string().nullable(),
});

export type AskQuestionRequest = z.infer<typeof ASK_QUESTION_REQUEST>;

export const ASK_QUESTION_RESPONSE = CONVERSATION_TURN_RESPONSE;

export type AskQuestionResponse = z.infer<typeof ASK_QUESTION_RESPONSE>;

export const ASK_QUESTION_CONFIRMATION_RESPONSE = AGENT_CONFIRMATION_RESPONSE;

export type AskQuestionConfirmationResponse = z.infer<
  typeof ASK_QUESTION_CONFIRMATION_RESPONSE
>;
