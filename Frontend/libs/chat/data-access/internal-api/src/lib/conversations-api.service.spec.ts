import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import * as z from 'zod';
import { ChatApiService } from '#kb-agent/chat/data-access/chat';
import { ConversationsApiService } from './conversations-api.service';
import { provideInternalChatApi } from './provide-internal-chat-api';

const NO_CONTENT = { status: 204, statusText: 'No Content' };
const CONVERSATION_ID = '0190a2b4-7c3d-7e5f-8a9b-0c1d2e3f4a01';

const QUESTION = {
  id: '0190a2b4-7c3d-7e5f-8a9b-0c1d2e3f4a11',
  role: 'User',
  content: 'Notice?',
  hidden: false,
  citations: [],
  createdAt: '2026-12-05T10:00:00+00:00',
};

const ANSWER = {
  id: '0190a2b4-7c3d-7e5f-8a9b-0c1d2e3f4a12',
  role: 'Assistant',
  content: '90 days.[[0190a2b4-7c3d-7e5f-8a9b-0c1d2e3f4a21]]',
  hidden: false,
  citations: [
    {
      documentId: '0190a2b4-7c3d-7e5f-8a9b-0c1d2e3f4a21',
      documentName: 'Supplier contract.pdf',
    },
  ],
  createdAt: '2026-12-05T10:00:05+00:00',
};

const TURN = {
  conversationId: CONVERSATION_ID,
  title: 'Notice?',
  question: QUESTION,
  answer: ANSWER,
};

describe('ConversationsApiService', () => {
  let conversationsApiService: ConversationsApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideInternalChatApi(),
      ],
    });
    conversationsApiService = TestBed.inject(ConversationsApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('is the backend of the chat', () => {
    expect(TestBed.inject(ChatApiService)).toBe(conversationsApiService);
  });

  it('searches the conversations, most recently updated first', async () => {
    const page = { items: [], totalCount: 0, offset: 30, limit: 30 };
    const found = conversationsApiService.searchConversations('travel', {
      offset: 30,
      limit: 30,
    });
    const request = http.expectOne(
      (candidate) =>
        candidate.method === 'POST' &&
        candidate.url === '/api/internal/conversations/search',
    );
    request.flush(page);

    expect(request.request.body).toEqual({ search: 'travel' });
    expect(request.request.params.get('offset')).toBe('30');
    expect(request.request.params.get('limit')).toBe('30');
    expect(request.request.params.get('sort')).toBe('UpdatedAtDesc');
    await expect(found).resolves.toEqual(page);
  });

  it('reads a conversation with its messages', async () => {
    const conversation = {
      id: CONVERSATION_ID,
      title: 'Notice?',
      createdAt: QUESTION.createdAt,
      updatedAt: ANSWER.createdAt,
      messages: [
        QUESTION,
        { ...ANSWER, content: null, hidden: true, citations: [] },
      ],
    };
    const read = conversationsApiService.getConversation(CONVERSATION_ID);
    http
      .expectOne({
        method: 'GET',
        url: `/api/internal/conversations/${CONVERSATION_ID}`,
      })
      .flush(conversation);

    await expect(read).resolves.toEqual(conversation);
  });

  it('starts a conversation with its first question', async () => {
    const started = conversationsApiService.startConversation('Notice?');
    const request = http.expectOne({
      method: 'POST',
      url: '/api/internal/conversations',
    });
    request.flush(TURN);

    expect(request.request.body).toEqual({ question: 'Notice?' });
    await expect(started).resolves.toEqual(TURN);
  });

  it('asks a question in a conversation', async () => {
    const asked = conversationsApiService.askQuestion(
      CONVERSATION_ID,
      'Renewal?',
    );
    const request = http.expectOne({
      method: 'POST',
      url: `/api/internal/conversations/${CONVERSATION_ID}/ask`,
    });
    request.flush(TURN);

    expect(request.request.body).toEqual({ question: 'Renewal?' });
    await expect(asked).resolves.toEqual(TURN);
  });

  it('rejects answers that do not match the contract', async () => {
    const asked = conversationsApiService.askQuestion(
      CONVERSATION_ID,
      'Renewal?',
    );
    http
      .expectOne(`/api/internal/conversations/${CONVERSATION_ID}/ask`)
      .flush({ ...TURN, answer: { ...ANSWER, role: 'System' } });

    await expect(asked).rejects.toBeInstanceOf(z.ZodError);
  });

  it('deletes a conversation', async () => {
    const deleted = conversationsApiService.deleteConversation(CONVERSATION_ID);
    http
      .expectOne({
        method: 'DELETE',
        url: `/api/internal/conversations/${CONVERSATION_ID}`,
      })
      .flush(null, NO_CONTENT);

    await expect(deleted).resolves.toBeUndefined();
  });
});
