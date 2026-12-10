import { BreakpointObserver } from '@angular/cdk/layout';
import { signal } from '@angular/core';
import { provideRouter, RouterOutlet } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { render, screen } from '@testing-library/angular';
import { of } from 'rxjs';
import { ChatFacade, ChatModelsFacade } from '#kb-agent/chat/data-access/chat';
import { ChatComponent } from './chat.component';

const CONVERSATION_ID = '0190a2b4-7c3d-7e5f-8a9b-0c1d2e3f4a01';

const chatModelsFacade = {
  models: signal([]).asReadonly(),
  modelId: signal(null).asReadonly(),
  load: vi.fn(() => Promise.resolve()),
};

async function renderChat(url: string, handset: boolean) {
  const conversationId = signal<string | null>(null);
  const chatFacade = {
    conversations: signal([]).asReadonly(),
    hasMoreConversations: signal(false).asReadonly(),
    search: signal('').asReadonly(),
    loadingConversations: signal(false).asReadonly(),
    conversationId: conversationId.asReadonly(),
    title: signal(null).asReadonly(),
    messages: signal([]).asReadonly(),
    loadingMessages: signal(false).asReadonly(),
    pendingQuestion: signal(null).asReadonly(),
    searchConversations: vi.fn(() => Promise.resolve()),
    open: vi.fn((id: string | null) => {
      conversationId.set(id);
      return Promise.resolve();
    }),
  };
  const { navigate } = await render('<router-outlet />', {
    imports: [RouterOutlet],
    routes: [
      { path: 'chat', component: ChatComponent },
      { path: 'chat/:conversationId', component: ChatComponent },
    ],
    providers: [
      provideRouter([]),
      provideTranslateService(),
      { provide: ChatFacade, useValue: chatFacade },
      { provide: ChatModelsFacade, useValue: chatModelsFacade },
      {
        provide: BreakpointObserver,
        useValue: { observe: () => of({ matches: handset, breakpoints: {} }) },
      },
    ],
  });
  await navigate(url);
  return chatFacade;
}

describe('ChatComponent', () => {
  it('lists the conversations and opens the one in the URL', async () => {
    const chatFacade = await renderChat(`/chat/${CONVERSATION_ID}`, false);

    await vi.waitFor(() =>
      expect(chatFacade.open).toHaveBeenLastCalledWith(CONVERSATION_ID),
    );
    expect(chatFacade.searchConversations).toHaveBeenCalledWith('');
    expect(chatModelsFacade.load).toHaveBeenCalled();
    expect(
      screen.getAllByRole('navigation', { name: 'chat.conversations.label' }),
    ).not.toHaveLength(0);
  });

  it('shows only the open conversation on handsets', async () => {
    const chatFacade = await renderChat(`/chat/${CONVERSATION_ID}`, true);

    await vi.waitFor(() =>
      expect(chatFacade.open).toHaveBeenLastCalledWith(CONVERSATION_ID),
    );
    await vi.waitFor(() =>
      expect(
        screen.queryAllByRole('navigation', {
          name: 'chat.conversations.label',
        }),
      ).toHaveLength(0),
    );
  });
});
