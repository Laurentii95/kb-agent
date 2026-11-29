import * as z from 'zod';
import { CLIENT_APPS } from '../client-app';

export const REQUEST_PASSWORD_RESET_REQUEST = z.object({
  email: z.string(),
  app: z.enum(CLIENT_APPS),
});

export type RequestPasswordResetRequest = z.infer<
  typeof REQUEST_PASSWORD_RESET_REQUEST
>;
