import { signal } from '@angular/core';
import { provideRouter, Router } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import { ChatFacade } from '#kb-agent/chat/data-access/chat';
import { QuestionFormComponent } from './question-form.component';

const CONVERSATION_ID = '0190a2b4-7c3d-7e5f-8a9b-0c1d2e3f4a01';
const QUESTION = 'chat.question.label';
const SEND = { name: 'chat.question.send' };

function fakeChatFacade() {
  const conversationId = signal<string | null>(null);
  return {
    conversationId: conversationId.asReadonly(),
    pendingQuestion: signal<string | null>(null).asReadonly(),
    ask: vi.fn<ChatFacade['ask']>(() => {
      conversationId.set(CONVERSATION_ID);
      return Promise.resolve(CONVERSATION_ID);
    }),
  };
}

async function renderForm(chatFacade: ReturnType<typeof fakeChatFacade>) {
  await render(QuestionFormComponent, {
    providers: [
      provideRouter([]),
      provideTranslateService(),
      { provide: ChatFacade, useValue: chatFacade },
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
    expect(chatFacade.ask).toHaveBeenCalledWith('Notice period?');
    expect(question().value).toBe('');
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
