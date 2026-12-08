import { Component, computed, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { BadgeComponent, BadgeTone } from '#kb-agent/shared/ui/badge';
import { ROLE_LABELS, RoleName } from '../role-labels';

interface RoleBadge {
  icon: string;
  tone: BadgeTone;
}

const ROLE_BADGES: Record<RoleName, RoleBadge> = {
  Owner: { icon: 'shield_person', tone: 'tertiary' },
  Admin: { icon: 'admin_panel_settings', tone: 'tertiary' },
  Member: { icon: 'person', tone: 'neutral' },
};

/**
 * The badge of a role in a tenant, with its icon and its translated name: the owners and the administrators stand
 * out in the tertiary color role, the members are neutral.
 */
@Component({
  selector: 'kb-role-badge',
  imports: [BadgeComponent, TranslatePipe],
  templateUrl: './role-badge.component.html',
  styleUrl: './role-badge.component.scss',
})
export class RoleBadgeComponent {
  /**
   * The role shown.
   */
  public readonly role = input.required<RoleName>();

  protected readonly badge = computed(() => ROLE_BADGES[this._role()]);
  protected readonly label = computed(() => ROLE_LABELS[this._role()]);

  private readonly _role = this.role;
}
