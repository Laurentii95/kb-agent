import * as z from 'zod';
import { LANGUAGES } from '../languages';

export const SIGN_UP_REQUEST = z.object({
  email: z.string(),
  password: z.string(),
  workspaceName: z.string(),
  language: z.enum(LANGUAGES),
});

export type SignUpRequest = z.infer<typeof SIGN_UP_REQUEST>;
