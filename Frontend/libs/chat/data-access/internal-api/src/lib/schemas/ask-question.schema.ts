import * as z from 'zod';
import { CONVERSATION_TURN_RESPONSE } from './conversation-message.schema';

export const ASK_QUESTION_REQUEST = z.object({
  question: z.string(),
});

export type AskQuestionRequest = z.infer<typeof ASK_QUESTION_REQUEST>;

export const ASK_QUESTION_RESPONSE = CONVERSATION_TURN_RESPONSE;

export type AskQuestionResponse = z.infer<typeof ASK_QUESTION_RESPONSE>;
