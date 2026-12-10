import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { provideRouter, Router } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import { of } from 'rxjs';
import {
  ChatFacade,
  ChatMessage,
  ChatModelsFacade,
} from '#kb-agent/chat/data-access/chat';
import { DeleteConversationDialogComponent } from '../delete-conversation-dialog/delete-conversation-dialog.component';
import { ChatThreadComponent } from './chat-thread.component';

const CONVERSATION_ID = '0190a2b4-7c3d-7e5f-8a9b-0c1d2e3f4a01';
const TITLE = 'Notice period';
const DELETE = { name: 'chat.conversations.delete.action' };

const QUESTION: ChatMessage = {
  id: '0190a2b4-7c3d-7e5f-8a9b-0c1d2e3f4a11',
  role: 'User',
  content: 'Notice period?',
  hidden: false,
  citations: [],
  createdAt: '2026-12-05T10:00:00+00:00',
};

function fakeChatFacade(
  messages: readonly ChatMessage[],
  pendingQuestion: string | null,
  title: string | null = null,
) {
  return {
    messages: signal(messages).asReadonly(),
    loadingMessages: signal(false).asReadonly(),
    pendingQuestion: signal(pendingQuestion).asReadonly(),
    conversationId: signal(
      title === null ? null : CONVERSATION_ID,
    ).asReadonly(),
    title: signal(title).asReadonly(),
    delete: vi.fn(() => Promise.resolve()),
  };
}

function fakeDialog(confirmed: boolean) {
  return { open: vi.fn(() => ({ afterClosed: () => of(confirmed) })) };
}

async function renderThread(
  messages: readonly ChatMessage[],
  pendingQuestion: string | null,
  chatFacade = fakeChatFacade(messages, pendingQuestion),
  dialog = fakeDialog(true),
) {
  await render(ChatThreadComponent, {
    providers: [
      provideRouter([{ path: 'chat', children: [] }]),
      provideTranslateService(),
      { provide: ChatFacade, useValue: chatFacade },
      { provide: MatDialog, useValue: dialog },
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

  it('shows the title of the open conversation', async () => {
    await renderThread(
      [QUESTION],
      null,
      fakeChatFacade([QUESTION], null, TITLE),
    );

    expect(screen.getByRole('heading', { name: TITLE })).toBeTruthy();
  });

  it('has no title and nothing to delete in a new conversation', async () => {
    await renderThread([], null);

    expect(screen.queryByRole('heading')).toBeNull();
    expect(screen.queryByRole('button', DELETE)).toBeNull();
  });

  it('deletes the open conversation after the confirmation', async () => {
    const chatFacade = fakeChatFacade([QUESTION], null, TITLE);
    const dialog = fakeDialog(true);
    await renderThread([QUESTION], null, chatFacade, dialog);

    fireEvent.click(screen.getByRole('button', DELETE));

    expect(dialog.open).toHaveBeenCalledWith(
      DeleteConversationDialogComponent,
      { data: TITLE },
    );
    await vi.waitFor(() =>
      expect(chatFacade.delete).toHaveBeenCalledWith(CONVERSATION_ID),
    );
    await vi.waitFor(() => expect(TestBed.inject(Router).url).toBe('/chat'));
  });

  it('keeps the conversation when the deletion is not confirmed', async () => {
    const chatFacade = fakeChatFacade([QUESTION], null, TITLE);
    await renderThread([QUESTION], null, chatFacade, fakeDialog(false));

    fireEvent.click(screen.getByRole('button', DELETE));

    await vi.waitFor(() => expect(chatFacade.delete).not.toHaveBeenCalled());
  });
});
