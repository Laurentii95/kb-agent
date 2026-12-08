import { TestBed } from '@angular/core/testing';
import {
  ChatApiService,
  ChatModel,
  ChatReply,
} from '#kb-agent/chat/data-access/chat';
import { ConversationsApiService } from './conversations-api.service';
import { InternalChatApiService } from './internal-chat-api.service';
import { LlmModelsApiService } from './llm-models-api.service';
import { provideInternalChatApi } from './provide-internal-chat-api';

const CONVERSATION_ID = '0190a2b4-7c3d-7e5f-8a9b-0c1d2e3f4a01';
const AGENT_REQUEST_ID = '0190a2b4-7c3d-7e5f-8a9b-0c1d2e3f4a31';
const MODEL_ID = 'claude-haiku-5-5';

const MODEL: ChatModel = {
  id: MODEL_ID,
  provider: 'Anthropic',
  displayName: 'Claude Haiku 5.5',
  category: 'Fast',
  isDefault: true,
};

const PAUSED: ChatReply = {
  kind: 'confirmationRequired',
  confirmation: {
    agentRequestId: AGENT_REQUEST_ID,
    reason: 'ExpensiveRequest',
    spentCostUsd: 0,
    estimatedCostUsd: 1.5,
  },
};

function fakeConversationsApi() {
  return {
    searchConversations: vi.fn<ConversationsApiService['searchConversations']>(
      () => Promise.resolve({ items: [], totalCount: 0, offset: 0, limit: 30 }),
    ),
    getConversation: vi.fn<ConversationsApiService['getConversation']>(),
    startConversation: vi.fn<ConversationsApiService['startConversation']>(() =>
      Promise.resolve(PAUSED),
    ),
    askQuestion: vi.fn<ConversationsApiService['askQuestion']>(() =>
      Promise.resolve(PAUSED),
    ),
    deleteConversation: vi.fn<ConversationsApiService['deleteConversation']>(
      () => Promise.resolve(),
    ),
  };
}

describe('InternalChatApiService', () => {
  let conversationsApi: ReturnType<typeof fakeConversationsApi>;
  let chatApiService: ChatApiService;

  beforeEach(() => {
    conversationsApi = fakeConversationsApi();
    TestBed.configureTestingModule({
      providers: [
        provideInternalChatApi(),
        { provide: ConversationsApiService, useValue: conversationsApi },
        {
          provide: LlmModelsApiService,
          useValue: {
            searchLlmModels: () =>
              Promise.resolve({
                items: [MODEL],
                totalCount: 1,
                offset: 0,
                limit: 200,
              }),
          },
        },
      ],
    });
    chatApiService = TestBed.inject(ChatApiService);
  });

  it('is the backend of the chat', () => {
    expect(chatApiService).toBe(TestBed.inject(InternalChatApiService));
  });

  it('lists the models the user can use', async () => {
    await expect(chatApiService.getModels()).resolves.toEqual([MODEL]);
  });

  it('starts a conversation with the chosen model', async () => {
    await expect(
      chatApiService.startConversation('Notice?', MODEL_ID, null),
    ).resolves.toEqual(PAUSED);

    expect(conversationsApi.startConversation).toHaveBeenCalledWith(
      'Notice?',
      MODEL_ID,
      null,
    );
  });

  it('asks in a conversation with the chosen model', async () => {
    await chatApiService.askQuestion(
      CONVERSATION_ID,
      'Renewal?',
      MODEL_ID,
      AGENT_REQUEST_ID,
    );

    expect(conversationsApi.askQuestion).toHaveBeenCalledWith(
      CONVERSATION_ID,
      'Renewal?',
      MODEL_ID,
      AGENT_REQUEST_ID,
    );
  });

  it('searches, reads and deletes the conversations', async () => {
    await chatApiService.searchConversations('travel', {
      offset: 0,
      limit: 30,
    });
    await chatApiService.deleteConversation(CONVERSATION_ID);

    expect(conversationsApi.searchConversations).toHaveBeenCalledWith(
      'travel',
      { offset: 0, limit: 30 },
    );
    expect(conversationsApi.deleteConversation).toHaveBeenCalledWith(
      CONVERSATION_ID,
    );
  });
});
