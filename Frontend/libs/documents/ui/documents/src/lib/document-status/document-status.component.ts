import { Component, input } from '@angular/core';
import { MatIcon } from '@angular/material/icon';
import { MatProgressSpinner } from '@angular/material/progress-spinner';

/**
 * The stage of the ingestion of a document, as the status shows it: still running, completed or failed.
 */
export type DocumentStatusStage = 'running' | 'completed' | 'failed';

const SPINNER_DIAMETER = 16;

/**
 * The status of the ingestion of a document: a spinner while it runs, an icon once it completes or fails, its label
 * and, for a failed document, why it failed.
 */
@Component({
  selector: 'kb-document-status',
  imports: [MatIcon, MatProgressSpinner],
  templateUrl: './document-status.component.html',
  styleUrl: './document-status.component.scss',
})
export class DocumentStatusComponent {
  /**
   * The stage of the ingestion.
   */
  public readonly stage = input.required<DocumentStatusStage>();

  /**
   * The translated label of the status.
   */
  public readonly label = input.required<string>();

  /**
   * The translated reason of a failure, if any.
   */
  public readonly reason = input<string | null>(null);

  protected readonly spinnerDiameter = SPINNER_DIAMETER;
}
