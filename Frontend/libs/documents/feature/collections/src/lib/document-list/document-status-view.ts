import { CollectionDocument } from '#kb-agent/documents/data-access/documents';
import { DocumentStatusStage } from '#kb-agent/documents/ui/documents';

/**
 * The status of a document as the list shows it: the stage of its ingestion and the translation keys of its label and
 * of its failure reason.
 */
export interface DocumentStatusView {
  stage: DocumentStatusStage;
  labelKey: string;
  reasonKey: string | null;
}

/**
 * Describes the status of the ingestion of a document for the list.
 *
 * @param document The document.
 * @returns The stage, and the translation keys of the label and of the failure reason.
 */
export function documentStatusView(
  document: CollectionDocument,
): DocumentStatusView {
  return {
    stage: stageOf(document),
    labelKey: `documents.documents.statuses.${document.status}`,
    reasonKey:
      document.failureReason === null
        ? null
        : `documents.documents.failureReasons.${document.failureReason}`,
  };
}

function stageOf(document: CollectionDocument): DocumentStatusStage {
  switch (document.status) {
    case 'Ready':
      return 'completed';
    case 'Failed':
      return 'failed';
    default:
      return 'running';
  }
}
