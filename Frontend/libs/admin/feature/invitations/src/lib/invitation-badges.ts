import { InvitationStatus } from '#kb-agent/admin/data-access/invitations';
import { BadgeTone } from '#kb-agent/shared/ui/badge';

/**
 * How a badge looks: its icon and its color role.
 */
export interface InvitationBadge {
  icon: string;
  tone: BadgeTone;
}

/**
 * The badge of each invitation state: the pending ones stand out, the closed ones are neutral or, when revoked, an error.
 */
export const STATUS_BADGES: Record<InvitationStatus, InvitationBadge> = {
  Pending: { icon: 'schedule', tone: 'primary' },
  Accepted: { icon: 'check_circle', tone: 'secondary' },
  Revoked: { icon: 'block', tone: 'error' },
  Expired: { icon: 'timer_off', tone: 'neutral' },
};
