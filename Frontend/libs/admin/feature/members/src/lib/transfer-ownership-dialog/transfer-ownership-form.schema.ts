import * as z from 'zod';

export const TRANSFER_OWNERSHIP_FORM = z.object({
  password: z.string().min(1, 'admin.members.validation.passwordRequired'),
});

export type TransferOwnershipForm = z.infer<typeof TRANSFER_OWNERSHIP_FORM>;
