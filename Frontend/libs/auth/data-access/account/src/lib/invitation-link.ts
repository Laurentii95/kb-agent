import * as z from 'zod';
import { readFragmentValues } from './fragment-values';

const INVITATION_LINK = z.object({
  tenantId: z.uuid(),
  invitationId: z.uuid(),
  token: z.string().min(1),
});

/**
 * The values of an invitation email link: the inviting tenant, the invitation and its secret token.
 */
export type InvitationLink = z.infer<typeof INVITATION_LINK>;

/**
 * Reads the values an invitation email link carries in its fragment.
 *
 * @param fragment The fragment of the current URL as the router gives it: without `#` and already decoded.
 * @returns The values of the link, or `null` when the fragment is missing or malformed.
 */
export function readInvitationLink(
  fragment: string | null,
): InvitationLink | null {
  const link = INVITATION_LINK.safeParse(readFragmentValues(fragment));
  return link.success ? link.data : null;
}
