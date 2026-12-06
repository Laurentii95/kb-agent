import { render, screen } from '@testing-library/angular';
import { CitationChipComponent } from './citation-chip.component';

describe('CitationChipComponent', () => {
  it('shows the number of the source, named after its document', async () => {
    await render(CitationChipComponent, {
      inputs: { number: 2, documentName: 'Supplier contract.pdf' },
    });

    expect(
      screen.getByRole('img', { name: 'Supplier contract.pdf' }).textContent,
    ).toBe('2');
  });
});
