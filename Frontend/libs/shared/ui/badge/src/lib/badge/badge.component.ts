import { Component, computed, input } from '@angular/core';
import { MatIcon } from '@angular/material/icon';

/**
 * The color role of a badge: the container color it is drawn with.
 */
export type BadgeTone =
  'primary' | 'secondary' | 'tertiary' | 'neutral' | 'error';

const TONE_SURFACES: Record<BadgeTone, string> = {
  primary: 'primary-container',
  secondary: 'secondary-container',
  tertiary: 'tertiary-container',
  neutral: 'surface-container-highest',
  error: 'error-container',
};

/**
 * A short label on a tonal pill, with an optional leading icon, that classifies the element it accompanies. The label
 * is the content of the element.
 */
@Component({
  imports: [MatIcon],
  selector: 'kb-badge',
  styleUrl: './badge.component.scss',
  templateUrl: './badge.component.html',
})
export class BadgeComponent {
  /**
   * The color role of the badge.
   */
  public readonly tone = input<BadgeTone>('neutral');

  /**
   * The name of the Material Symbol shown before the label, or `null` for none.
   */
  public readonly icon = input<string | null>(null);

  protected readonly surface = computed(() => TONE_SURFACES[this._tone()]);

  private readonly _tone = this.tone;
}
