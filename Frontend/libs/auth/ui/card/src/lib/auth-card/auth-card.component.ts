import { Component, input, linkedSignal } from '@angular/core';
import { MatCard, MatCardContent } from '@angular/material/card';
import { MatIcon } from '@angular/material/icon';

/**
 * The card of an account page: a colored header with its icon and title, then the page content; content marked with
 * the `kbAuthCardLinks` attribute is shown below, as links to the other account pages. The card shakes when a request
 * of the page fails.
 */
@Component({
  selector: 'kb-auth-card',
  imports: [MatCard, MatCardContent, MatIcon],
  templateUrl: './auth-card.component.html',
  styleUrl: './auth-card.component.scss',
})
export class AuthCardComponent {
  /**
   * The title of the page, already translated.
   */
  public readonly heading = input.required<string>();

  /**
   * The Material Symbols name of the icon shown next to the title.
   */
  public readonly icon = input.required<string>();

  /**
   * How many requests of the page have failed; the card shakes every time it grows.
   */
  public readonly failures = input(0);

  protected readonly shaking = linkedSignal({
    source: this.failures,
    computation: (failures) => failures > 0,
  });

  protected stopShaking(): void {
    this.shaking.set(false);
  }
}
