import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA } from '@angular/material/dialog';
import { provideTranslateService, TranslateService } from '@ngx-translate/core';
import { render, screen } from '@testing-library/angular';
import { ChatCostConfirmation } from '#kb-agent/chat/data-access/chat';
import { PreferencesFacade } from '#kb-agent/shared/data-access/preferences';
import { CostConfirmationDialogComponent } from './cost-confirmation-dialog.component';

const CONFIRMATION: ChatCostConfirmation = {
  agentRequestId: '0190a2b4-7c3d-7e5f-8a9b-0c1d2e3f4a31',
  reason: 'TokenBudgetReached',
  spentCostUsd: 0.0123,
  estimatedCostUsd: 1.5,
};

async function renderDialog(confirmation: ChatCostConfirmation) {
  await render(CostConfirmationDialogComponent, {
    providers: [
      provideTranslateService({ lang: 'en' }),
      { provide: MAT_DIALOG_DATA, useValue: confirmation },
      {
        provide: PreferencesFacade,
        useValue: { language: signal('en').asReadonly() },
      },
    ],
    configureTestBed: () =>
      TestBed.inject(TranslateService).setTranslation('en', {
        chat: {
          costConfirmation: {
            expensiveRequest: 'Up to {{estimated}}.',
            tokenBudgetReached: '{{spent}} so far, up to {{estimated}}.',
          },
        },
      }),
  });
}

describe('CostConfirmationDialogComponent', () => {
  it('shows the cost spent so far and the estimated cost of a long answer', async () => {
    await renderDialog(CONFIRMATION);

    expect(screen.getByText('$0.0123 so far, up to $1.50.')).toBeTruthy();
  });

  it('shows the estimated cost of an expensive question', async () => {
    await renderDialog({ ...CONFIRMATION, reason: 'ExpensiveRequest' });

    expect(screen.getByText('Up to $1.50.')).toBeTruthy();
  });

  it('offers to cancel or to continue', async () => {
    await renderDialog(CONFIRMATION);

    expect(
      screen.getByRole('button', { name: 'chat.costConfirmation.cancel' }),
    ).toBeTruthy();
    expect(
      screen.getByRole('button', { name: 'chat.costConfirmation.confirm' }),
    ).toBeTruthy();
  });
});
