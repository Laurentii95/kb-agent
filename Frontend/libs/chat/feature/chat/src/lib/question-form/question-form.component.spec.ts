import { signal } from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import { provideRouter, Router } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import { of } from 'rxjs';
import {
  ChatCostConfirmation,
  ChatFacade,
  ChatModelsFacade,
} from '#kb-agent/chat/data-access/chat';
import { CostConfirmationDialogComponent } from '../cost-confirmation-dialog/cost-confirmation-dialog.component';
import { QuestionFormComponent } from './question-form.component';

const CONVERSATION_ID = '0190a2b4-7c3d-7e5f-8a9b-0c1d2e3f4a01';
const QUESTION = 'chat.question.label';
const SEND = { name: 'chat.question.send' };

const CONFIRMATION: ChatCostConfirmation = {
  agentRequestId: '0190a2b4-7c3d-7e5f-8a9b-0c1d2e3f4a31',
  reason: 'ExpensiveRequest',
  spentCostUsd: 0.01,
  estimatedCostUsd: 1.5,
};

function fakeChatFacade() {
  const conversationId = signal<string | null>(null);
  return {
    conversationId: conversationId.asReadonly(),
    pendingQuestion: signal<string | null>(null).asReadonly(),
    ask: vi.fn<ChatFacade['ask']>(() => {
      conversationId.set(CONVERSATION_ID);
      return Promise.resolve({
        kind: 'answered',
        conversationId: CONVERSATION_ID,
      });
    }),
  };
}

function fakeDialog(confirmed: boolean) {
  return { open: vi.fn(() => ({ afterClosed: () => of(confirmed) })) };
}

async function renderForm(
  chatFacade: ReturnType<typeof fakeChatFacade>,
  dialog = fakeDialog(true),
) {
  await render(QuestionFormComponent, {
    providers: [
      provideRouter([]),
      provideTranslateService(),
      { provide: ChatFacade, useValue: chatFacade },
      {
        provide: ChatModelsFacade,
        useValue: {
          models: signal([]).asReadonly(),
          modelId: signal(null).asReadonly(),
        },
      },
      { provide: MatDialog, useValue: dialog },
    ],
  });
}

function question(): HTMLTextAreaElement {
  return screen.getByLabelText<HTMLTextAreaElement>(QUESTION);
}

function typeQuestion(value: string): void {
  fireEvent.input(question(), { target: { value } });
}

describe('QuestionFormComponent', () => {
  it('tells how to send the question and start a new line', async () => {
    await renderForm(fakeChatFacade());

    expect(screen.getByText('chat.question.hint')).toBeTruthy();
  });

  it('asks the trimmed question on Enter and opens its conversation', async () => {
    const chatFacade = fakeChatFacade();
    await renderForm(chatFacade);
    const navigate = vi
      .spyOn(Router.prototype, 'navigateByUrl')
      .mockResolvedValue(true);

    typeQuestion('  Notice period? ');
    fireEvent.keyDown(question(), { key: 'Enter' });

    await vi.waitFor(() =>
      expect(navigate).toHaveBeenCalledWith(`/chat/${CONVERSATION_ID}`),
    );
    expect(chatFacade.ask).toHaveBeenCalledWith('Notice period?', null);
    expect(question().value).toBe('');
  });

  it('asks again with the confirmed request once the user confirms the cost', async () => {
    const chatFacade = fakeChatFacade();
    chatFacade.ask.mockResolvedValueOnce({
      kind: 'confirmationRequired',
      confirmation: CONFIRMATION,
    });
    const dialog = fakeDialog(true);
    await renderForm(chatFacade, dialog);
    vi.spyOn(Router.prototype, 'navigateByUrl').mockResolvedValue(true);

    typeQuestion('Summarize all the documents.');
    fireEvent.click(screen.getByRole('button', SEND));

    await vi.waitFor(() =>
      expect(chatFacade.ask).toHaveBeenLastCalledWith(
        'Summarize all the documents.',
        CONFIRMATION.agentRequestId,
      ),
    );
    expect(dialog.open).toHaveBeenCalledWith(CostConfirmationDialogComponent, {
      data: CONFIRMATION,
    });
  });

  it('gives the question back when the user does not confirm the cost', async () => {
    const chatFacade = fakeChatFacade();
    chatFacade.ask.mockResolvedValueOnce({
      kind: 'confirmationRequired',
      confirmation: CONFIRMATION,
    });
    await renderForm(chatFacade, fakeDialog(false));

    typeQuestion('Summarize all the documents.');
    fireEvent.click(screen.getByRole('button', SEND));

    await vi.waitFor(() =>
      expect(question().value).toBe('Summarize all the documents.'),
    );
    expect(chatFacade.ask).toHaveBeenCalledOnce();
  });

  it('does not ask on Shift+Enter', async () => {
    const chatFacade = fakeChatFacade();
    await renderForm(chatFacade);

    typeQuestion('Notice period?');
    fireEvent.keyDown(question(), { key: 'Enter', shiftKey: true });

    expect(chatFacade.ask).not.toHaveBeenCalled();
  });

  it('asks for a question before sending', async () => {
    const chatFacade = fakeChatFacade();
    await renderForm(chatFacade);

    fireEvent.click(screen.getByRole('button', SEND));

    expect(
      await screen.findByText('chat.validation.questionRequired'),
    ).toBeTruthy();
    expect(chatFacade.ask).not.toHaveBeenCalled();
  });

  it('does not flag the empty question when it loses focus', async () => {
    await renderForm(fakeChatFacade());

    fireEvent.focus(question());
    fireEvent.blur(question());

    expect(screen.queryByText('chat.validation.questionRequired')).toBeNull();
    expect(question().getAttribute('aria-invalid')).toBe('false');
  });

  it('gives the question back when it fails', async () => {
    const chatFacade = fakeChatFacade();
    chatFacade.ask.mockRejectedValue(new Error('refused'));
    await renderForm(chatFacade);

    typeQuestion('Notice period?');
    fireEvent.click(screen.getByRole('button', SEND));

    await vi.waitFor(() => expect(chatFacade.ask).toHaveBeenCalled());
    await vi.waitFor(() => expect(question().value).toBe('Notice period?'));
  });
});
