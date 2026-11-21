import * as z from 'zod';

export const GET_INFO_RESPONSE = z.object({
  version: z.string(),
});

export type GetInfoResponse = z.infer<typeof GET_INFO_RESPONSE>;
