import * as z from 'zod';

export const TRANSFER_OWNERSHIP_REQUEST = z.object({
  password: z.string(),
});

export type TransferOwnershipRequest = z.infer<
  typeof TRANSFER_OWNERSHIP_REQUEST
>;
