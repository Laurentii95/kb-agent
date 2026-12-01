import { render, screen } from '@testing-library/angular';
import {
  DocumentStatusComponent,
  DocumentStatusStage,
} from './document-status.component';

async function renderStatus(
  stage: DocumentStatusStage,
  label: string,
  reason: string | null = null,
): Promise<void> {
  await render(DocumentStatusComponent, {
    inputs: { stage, label, reason },
  });
}

describe('DocumentStatusComponent', () => {
  it('shows a running ingestion with a progress indicator', async () => {
    await renderStatus('running', 'Processing');

    expect(screen.getByRole('status').textContent).toContain('Processing');
    expect(screen.getByRole('progressbar', { hidden: true })).toBeTruthy();
  });

  it('shows a completed ingestion without a progress indicator', async () => {
    await renderStatus('completed', 'Ready');

    expect(screen.getByRole('status').textContent).toContain('Ready');
    expect(screen.queryByRole('progressbar', { hidden: true })).toBeNull();
  });

  it('shows why an ingestion failed', async () => {
    await renderStatus('failed', 'Failed', 'The file contains no text.');

    expect(screen.getByRole('status').textContent).toContain(
      'The file contains no text.',
    );
  });
});
