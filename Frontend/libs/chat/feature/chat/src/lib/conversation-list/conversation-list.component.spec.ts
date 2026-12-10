import { signal } from '@angular/core';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import {
  ChatConversationSummary,
  ChatFacade,
} from '#kb-agent/chat/data-access/chat';
import { ConversationListComponent } from './conversation-list.component';

const OLDER_ID = '0190a2b4-7c3d-7e5f-8a9b-0c1d2e3f4a02';

const CONVERSATION: ChatConversationSummary = {
  id: '0190a2b4-7c3d-7e5f-8a9b-0c1d2e3f4a01',
  title: 'Notice period?',
  createdAt: '2026-12-05T10:00:00+00:00',
  updatedAt: '2026-12-05T10:00:05+00:00',
};

async function renderList(
  conversations: readonly ChatConversationSummary[],
  search = '',
) {
  const chatFacade = {
    conversations: signal(conversations).asReadonly(),
    hasMoreConversations: signal(true).asReadonly(),
    search: signal(search).asReadonly(),
    loadingConversations: signal(false).asReadonly(),
    conversationId: signal(CONVERSATION.id).asReadonly(),
    searchConversations: vi.fn(() => Promise.resolve()),
    showMoreConversations: vi.fn(() => Promise.resolve()),
  };
  await render(ConversationListComponent, {
    providers: [
      provideRouter([{ path: 'chat', children: [] }]),
      provideTranslateService(),
      { provide: ChatFacade, useValue: chatFacade },
    ],
  });
  return chatFacade;
}

describe('ConversationListComponent', () => {
  beforeEach(() => {
    vi.useFakeTimers({ toFake: ['Date'], now: new Date(2026, 11, 5, 18, 0) });
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('links every conversation to its page, marking the open one', async () => {
    await renderList([CONVERSATION]);

    const link = screen.getByRole('link', { name: CONVERSATION.title });
    expect(link.getAttribute('href')).toBe(`/chat/${CONVERSATION.id}`);
    expect(link.getAttribute('aria-current')).toBe('page');
  });

  it('groups the conversations by the period of their last update', async () => {
    await renderList([
      CONVERSATION,
      {
        ...CONVERSATION,
        id: OLDER_ID,
        title: 'Travel policy',
        updatedAt: '2026-01-10T10:00:00+00:00',
      },
    ]);

    const headings = screen
      .getAllByRole('heading')
      .map((heading) => heading.textContent?.trim());
    expect(headings).toEqual([
      'chat.conversations.periods.Today',
      'chat.conversations.periods.Older',
    ]);
    expect(screen.getByRole('link', { name: 'Travel policy' })).toBeTruthy();
  });

  it('searches the conversations by title', async () => {
    const chatFacade = await renderList([CONVERSATION]);

    fireEvent.input(screen.getByRole('searchbox'), {
      target: { value: 'notice' },
    });
    fireEvent.submit(screen.getByRole('search'));

    expect(chatFacade.searchConversations).toHaveBeenCalledWith('notice');
  });

  it('shows more conversations', async () => {
    const chatFacade = await renderList([CONVERSATION]);

    fireEvent.click(
      screen.getByRole('button', { name: 'chat.conversations.showMore' }),
    );

    expect(chatFacade.showMoreConversations).toHaveBeenCalled();
  });

  it('tells when no conversation matches the search', async () => {
    await renderList([], 'missing');

    expect(screen.getByText('chat.conversations.noResults')).toBeTruthy();
  });
});
