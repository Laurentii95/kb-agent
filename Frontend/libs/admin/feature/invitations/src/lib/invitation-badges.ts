import {
  InvitationStatus,
  TenantRole,
} from '#kb-agent/admin/data-access/invitations';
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

/**
 * The badge of each role in the tenant, from the strongest, drawn in the tertiary role, to the members, neutral.
 */
export const ROLE_BADGES: Record<TenantRole, InvitationBadge> = {
  Owner: { icon: 'shield_person', tone: 'tertiary' },
  Admin: { icon: 'admin_panel_settings', tone: 'tertiary' },
  Member: { icon: 'person', tone: 'neutral' },
};
