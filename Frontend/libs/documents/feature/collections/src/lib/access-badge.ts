import { GrantLevel } from '#kb-agent/documents/data-access/collections';
import { BadgeTone } from '#kb-agent/shared/ui/badge';

/**
 * How the badge of a grant level looks: its icon and its color role.
 */
export interface AccessBadge {
  icon: string;
  tone: BadgeTone;
}

/**
 * The badge of each grant level, from the strongest, drawn in the tertiary role, to the read-only one, neutral.
 */
export const ACCESS_BADGES: Record<GrantLevel, AccessBadge> = {
  Manager: { icon: 'shield_person', tone: 'tertiary' },
  Contributor: { icon: 'edit_note', tone: 'secondary' },
  Viewer: { icon: 'visibility', tone: 'neutral' },
};
