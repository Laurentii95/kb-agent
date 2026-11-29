import * as z from 'zod';

export const RENEW_RECOVERY_CODES_REQUEST = z.object({
  password: z.string(),
});

export type RenewRecoveryCodesRequest = z.infer<
  typeof RENEW_RECOVERY_CODES_REQUEST
>;

export const RENEW_RECOVERY_CODES_RESPONSE = z.object({
  recoveryCodes: z.array(z.string()),
});

export type RenewRecoveryCodesResponse = z.infer<
  typeof RENEW_RECOVERY_CODES_RESPONSE
>;
