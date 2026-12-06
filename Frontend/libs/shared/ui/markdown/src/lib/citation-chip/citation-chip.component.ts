import { Component, input } from '@angular/core';
import { MatTooltip } from '@angular/material/tooltip';

/**
 * The marker of a document an answer cites: its number among the sources of the answer, with the name of the
 * document in a tooltip and as its accessible name.
 */
@Component({
  imports: [MatTooltip],
  selector: 'kb-citation-chip',
  styleUrl: './citation-chip.component.scss',
  templateUrl: './citation-chip.component.html',
})
export class CitationChipComponent {
  /**
   * The number of the source, from one, in the order the answer first cites it.
   */
  public readonly number = input.required<number>();

  /**
   * The name of the cited document.
   */
  public readonly documentName = input.required<string>();
}
