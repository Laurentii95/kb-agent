import { signal } from '@angular/core';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { render, screen } from '@testing-library/angular';
import {
  ChatFacade,
  ChatMessage,
  ChatModelsFacade,
} from '#kb-agent/chat/data-access/chat';
import { ChatThreadComponent } from './chat-thread.component';

const QUESTION: ChatMessage = {
  id: '0190a2b4-7c3d-7e5f-8a9b-0c1d2e3f4a11',
  role: 'User',
  content: 'Notice period?',
  hidden: false,
  citations: [],
  createdAt: '2026-12-05T10:00:00+00:00',
};

async function renderThread(
  messages: readonly ChatMessage[],
  pendingQuestion: string | null,
) {
  await render(ChatThreadComponent, {
    providers: [
      provideRouter([]),
      provideTranslateService(),
      {
        provide: ChatFacade,
        useValue: {
          messages: signal(messages).asReadonly(),
          loadingMessages: signal(false).asReadonly(),
          pendingQuestion: signal(pendingQuestion).asReadonly(),
          conversationId: signal(null).asReadonly(),
        },
      },
      {
        provide: ChatModelsFacade,
        useValue: {
          models: signal([]).asReadonly(),
          modelId: signal(null).asReadonly(),
        },
      },
    ],
  });
}

describe('ChatThreadComponent', () => {
  it('invites to ask a question in a new conversation', async () => {
    await renderThread([], null);

    expect(screen.getByText('chat.thread.empty')).toBeTruthy();
  });

  it('shows the messages of the conversation', async () => {
    await renderThread([QUESTION], null);

    expect(screen.getByRole('log').textContent).toContain('Notice period?');
    expect(screen.queryByText('chat.thread.empty')).toBeNull();
  });

  it('shows the question waiting for its answer', async () => {
    await renderThread([], 'Renewal?');

    expect(screen.getByRole('log').textContent).toContain('Renewal?');
    expect(screen.getByRole('status').textContent).toContain(
      'chat.thread.thinking',
    );
  });
});
