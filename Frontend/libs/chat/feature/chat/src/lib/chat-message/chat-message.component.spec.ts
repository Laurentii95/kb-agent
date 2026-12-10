import { provideTranslateService } from '@ngx-translate/core';
import { render, screen, within } from '@testing-library/angular';
import { ChatMessage } from '#kb-agent/chat/data-access/chat';
import { ChatMessageComponent } from './chat-message.component';

const DOCUMENT_ID = '0190a2b4-7c3d-7e5f-8a9b-0c1d2e3f4a21';

const ANSWER: ChatMessage = {
  id: '0190a2b4-7c3d-7e5f-8a9b-0c1d2e3f4a12',
  role: 'Assistant',
  content: `The notice is **90 days**.[[${DOCUMENT_ID}]]`,
  hidden: false,
  citations: [
    { documentId: DOCUMENT_ID, documentName: 'Supplier contract.pdf' },
  ],
  createdAt: '2026-12-05T10:00:05+00:00',
};

function renderMessage(message: ChatMessage) {
  return render(ChatMessageComponent, {
    inputs: { message },
    providers: [provideTranslateService()],
  });
}

describe('ChatMessageComponent', () => {
  it('shows a question as plain text', async () => {
    await renderMessage({
      ...ANSWER,
      role: 'User',
      content: 'What is **the** notice?',
      citations: [],
    });

    expect(
      screen.getByRole('article', { name: 'chat.message.question' })
        .textContent,
    ).toContain('What is **the** notice?');
  });

  it('renders an answer with its citations and its sources', async () => {
    const { container } = await renderMessage(ANSWER);

    expect(container.querySelector('strong')?.textContent).toBe('90 days');
    expect(
      screen.getByRole('img', { name: 'Supplier contract.pdf' }).textContent,
    ).toBe('1');
    const source = within(
      screen.getByRole('list', { name: 'chat.message.sources' }),
    ).getByRole('listitem');
    expect(within(source).getByText('1')).toBeTruthy();
    expect(within(source).getByText('Supplier contract.pdf')).toBeTruthy();
  });

  it('shows only a neutral text for a hidden answer', async () => {
    await renderMessage({
      ...ANSWER,
      content: null,
      hidden: true,
      citations: [],
    });

    expect(screen.getByText('chat.message.hidden')).toBeTruthy();
    expect(screen.queryByText('chat.message.sources')).toBeNull();
  });
});
