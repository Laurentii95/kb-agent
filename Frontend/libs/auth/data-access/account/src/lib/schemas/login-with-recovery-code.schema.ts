import * as z from 'zod';

export const LOGIN_WITH_RECOVERY_CODE_REQUEST = z.object({
  recoveryCode: z.string(),
});

export type LoginWithRecoveryCodeRequest = z.infer<
  typeof LOGIN_WITH_RECOVERY_CODE_REQUEST
>;
