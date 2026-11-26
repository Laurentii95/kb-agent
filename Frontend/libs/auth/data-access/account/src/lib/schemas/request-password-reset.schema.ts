import * as z from 'zod';

export const REQUEST_PASSWORD_RESET_REQUEST = z.object({
  email: z.string(),
});

export type RequestPasswordResetRequest = z.infer<
  typeof REQUEST_PASSWORD_RESET_REQUEST
>;
