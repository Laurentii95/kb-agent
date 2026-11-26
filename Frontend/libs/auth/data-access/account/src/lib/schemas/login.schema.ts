import * as z from 'zod';

export const LOGIN_REQUEST = z.object({
  email: z.string(),
  password: z.string(),
});

export type LoginRequest = z.infer<typeof LOGIN_REQUEST>;
