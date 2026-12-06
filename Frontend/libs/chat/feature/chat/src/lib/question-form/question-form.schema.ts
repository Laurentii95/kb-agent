import * as z from 'zod';

const QUESTION_MAX_LENGTH = 4000;

export const QUESTION_FORM = z.object({
  question: z
    .string()
    .trim()
    .min(1, 'chat.validation.questionRequired')
    .max(QUESTION_MAX_LENGTH, 'chat.validation.questionTooLong'),
});

export type QuestionForm = z.infer<typeof QUESTION_FORM>;
