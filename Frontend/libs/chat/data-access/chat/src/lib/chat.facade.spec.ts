import { TestBed } from '@angular/core/testing';
import { ChatApiService } from './chat-api.service';
import { ChatModelsFacade } from './chat-models.facade';
import { ChatFacade } from './chat.facade';
import {
  ChatConversation,
  ChatConversationSummary,
  ChatCostConfirmation,
  ChatMessage,
  ChatModel,
  ChatReply,
} from './chat.models';

const CONVERSATION_ID = '0190a2b4-7c3d-7e5f-8a9b-0c1d2e3f4a01';
const OTHER_CONVERSATION_ID = '0190a2b4-7c3d-7e5f-8a9b-0c1d2e3f4a02';

const FAST: ChatModel = {
  id: 'test-fast',
  provider: 'Anthropic',
  displayName: 'Test Fast',
  category: 'Fast',
  isDefault: true,
};
const ADVANCED: ChatModel = {
  id: 'test-advanced',
  provider: 'Anthropic',
  displayName: 'Test Advanced',
  category: 'Advanced',
  isDefault: false,
};

function message(
  id: string,
  role: ChatMessage['role'],
  content: string,
): ChatMessage {
  return {
    id,
    role,
    content,
    hidden: false,
    citations: [],
    createdAt: '2026-12-05T10:00:00+00:00',
  };
}

const QUESTION = message(
  '0190a2b4-7c3d-7e5f-8a9b-0c1d2e3f4a11',
  'User',
  'Notice?',
);
const ANSWER = message(
  '0190a2b4-7c3d-7e5f-8a9b-0c1d2e3f4a12',
  'Assistant',
  '90 days.',
);

const SUMMARY: ChatConversationSummary = {
  id: OTHER_CONVERSATION_ID,
  title: 'Travel policy',
  createdAt: '2026-12-01T10:00:00+00:00',
  updatedAt: '2026-12-01T10:00:00+00:00',
};

const CONVERSATION: ChatConversation = {
  id: CONVERSATION_ID,
  title: 'Notice?',
  createdAt: '2026-12-05T10:00:00+00:00',
  updatedAt: '2026-12-05T10:00:00+00:00',
  modelId: ADVANCED.id,
  messages: [QUESTION, ANSWER],
};

const ANSWERED: ChatReply = {
  kind: 'answered',
  turn: {
    conversationId: CONVERSATION_ID,
    title: 'Notice?',
    modelId: ADVANCED.id,
    question: QUESTION,
    answer: ANSWER,
  },
};

const AGENT_REQUEST_ID = '0190a2b4-7c3d-7e5f-8a9b-0c1d2e3f4a31';

const CONFIRMATION: ChatCostConfirmation = {
  agentRequestId: AGENT_REQUEST_ID,
  reason: 'TokenBudgetReached',
  spentCostUsd: 0.25,
  estimatedCostUsd: 1.5,
};

function fakeApi() {
  return {
    getModels: vi.fn<ChatApiService['getModels']>(() =>
      Promise.resolve([FAST, ADVANCED]),
    ),
    searchConversations: vi.fn<ChatApiService['searchConversations']>(() =>
      Promise.resolve({
        items: [SUMMARY],
        totalCount: 2,
        offset: 0,
        limit: 30,
      }),
    ),
    getConversation: vi.fn<ChatApiService['getConversation']>(() =>
      Promise.resolve(CONVERSATION),
    ),
    startConversation: vi.fn<ChatApiService['startConversation']>(() =>
      Promise.resolve(ANSWERED),
    ),
    askQuestion: vi.fn<ChatApiService['askQuestion']>(() =>
      Promise.resolve(ANSWERED),
    ),
    deleteConversation: vi.fn<ChatApiService['deleteConversation']>(() =>
      Promise.resolve(),
    ),
  };
}

describe('ChatFacade', () => {
  let chatApi: ReturnType<typeof fakeApi>;
  let chatFacade: ChatFacade;
  let chatModelsFacade: ChatModelsFacade;

  beforeEach(() => {
    chatApi = fakeApi();
    TestBed.configureTestingModule({
      providers: [{ provide: ChatApiService, useValue: chatApi }],
    });
    chatFacade = TestBed.inject(ChatFacade);
    chatModelsFacade = TestBed.inject(ChatModelsFacade);
  });

  it('lists the first conversations of a search', async () => {
    await chatFacade.searchConversations('  travel ');

    expect(chatApi.searchConversations).toHaveBeenCalledWith('travel', {
      offset: 0,
      limit: 30,
    });
    expect(chatFacade.conversations()).toEqual([SUMMARY]);
    expect(chatFacade.hasMoreConversations()).toBe(true);
  });

  it('searches every conversation when the text is empty', async () => {
    await chatFacade.searchConversations('');

    expect(chatApi.searchConversations).toHaveBeenCalledWith(null, {
      offset: 0,
      limit: 30,
    });
  });

  it('adds the next conversations after the listed ones', async () => {
    await chatFacade.searchConversations('');
    await chatFacade.showMoreConversations();

    expect(chatApi.searchConversations).toHaveBeenLastCalledWith(null, {
      offset: 1,
      limit: 30,
    });
    expect(chatFacade.conversations()).toHaveLength(2);
  });

  it('opens a conversation with its messages', async () => {
    await chatFacade.open(CONVERSATION_ID);

    expect(chatFacade.conversationId()).toBe(CONVERSATION_ID);
    expect(chatFacade.title()).toBe(CONVERSATION.title);
    expect(chatFacade.messages()).toEqual([QUESTION, ANSWER]);
  });

  it('has no title for a new conversation', async () => {
    await chatFacade.open(CONVERSATION_ID);

    await chatFacade.open(null);

    expect(chatFacade.title()).toBeNull();
  });

  it('does not read the open conversation again', async () => {
    await chatFacade.open(CONVERSATION_ID);
    await chatFacade.open(CONVERSATION_ID);

    expect(chatApi.getConversation).toHaveBeenCalledOnce();
  });

  it('starts a conversation with the first question', async () => {
    await chatFacade.searchConversations('');

    const outcome = await chatFacade.ask('Notice?', null);

    expect(chatApi.startConversation).toHaveBeenCalledWith(
      'Notice?',
      null,
      null,
    );
    expect(outcome).toEqual({
      kind: 'answered',
      conversationId: CONVERSATION_ID,
    });
    expect(chatFacade.conversationId()).toBe(CONVERSATION_ID);
    expect(chatFacade.title()).toBe('Notice?');
    expect(chatFacade.messages()).toEqual([QUESTION, ANSWER]);
    expect(chatFacade.conversations().map((listed) => listed.id)).toEqual([
      CONVERSATION_ID,
      OTHER_CONVERSATION_ID,
    ]);
    expect(chatFacade.pendingQuestion()).toBeNull();
  });

  it('asks in the open conversation and moves it to the top of the list', async () => {
    chatApi.searchConversations.mockResolvedValue({
      items: [SUMMARY, { ...SUMMARY, id: CONVERSATION_ID }],
      totalCount: 2,
      offset: 0,
      limit: 30,
    });
    await chatFacade.searchConversations('');
    await chatFacade.open(CONVERSATION_ID);

    await chatFacade.ask('Notice?', null);

    expect(chatApi.askQuestion).toHaveBeenCalledWith(
      CONVERSATION_ID,
      'Notice?',
      ADVANCED.id,
      null,
    );
    expect(chatFacade.messages()).toHaveLength(4);
    expect(chatFacade.conversations().map((listed) => listed.id)).toEqual([
      CONVERSATION_ID,
      OTHER_CONVERSATION_ID,
    ]);
    expect(chatFacade.hasMoreConversations()).toBe(false);
  });

  it('adds nothing while the cost of the question waits for confirmation', async () => {
    chatApi.startConversation.mockResolvedValue({
      kind: 'confirmationRequired',
      confirmation: CONFIRMATION,
    });

    const outcome = await chatFacade.ask('Notice?', null);

    expect(outcome).toEqual({
      kind: 'confirmationRequired',
      confirmation: CONFIRMATION,
    });
    expect(chatFacade.conversationId()).toBeNull();
    expect(chatFacade.messages()).toEqual([]);
    expect(chatFacade.conversations()).toEqual([]);
    expect(chatFacade.pendingQuestion()).toBeNull();
  });

  it('asks again with the request whose cost the user confirmed', async () => {
    await chatFacade.ask('Notice?', AGENT_REQUEST_ID);

    expect(chatApi.startConversation).toHaveBeenCalledWith(
      'Notice?',
      null,
      AGENT_REQUEST_ID,
    );
    expect(chatFacade.messages()).toEqual([QUESTION, ANSWER]);
  });

  it('shows the question while it waits for the answer', async () => {
    let answer: (reply: ChatReply) => void = () => undefined;
    chatApi.startConversation.mockReturnValue(
      new Promise((resolve) => (answer = resolve)),
    );

    const asked = chatFacade.ask('Notice?', null);

    expect(chatFacade.pendingQuestion()).toBe('Notice?');
    answer(ANSWERED);
    await asked;
    expect(chatFacade.pendingQuestion()).toBeNull();
  });

  it('keeps the messages when the question fails', async () => {
    chatApi.startConversation.mockRejectedValue(new Error('refused'));

    await expect(chatFacade.ask('Notice?', null)).rejects.toThrow('refused');
    expect(chatFacade.messages()).toEqual([]);
    expect(chatFacade.pendingQuestion()).toBeNull();
  });

  it('does not add the answer to a conversation opened in the meantime', async () => {
    let answer: (reply: ChatReply) => void = () => undefined;
    chatApi.startConversation.mockReturnValue(
      new Promise((resolve) => (answer = resolve)),
    );
    chatApi.getConversation.mockResolvedValue({
      ...CONVERSATION,
      id: OTHER_CONVERSATION_ID,
      messages: [],
    });

    const asked = chatFacade.ask('Notice?', null);
    await chatFacade.open(OTHER_CONVERSATION_ID);
    answer(ANSWERED);
    await asked;

    expect(chatFacade.conversationId()).toBe(OTHER_CONVERSATION_ID);
    expect(chatFacade.messages()).toEqual([]);
  });

  it('starts a conversation with the default model', async () => {
    await chatModelsFacade.load();

    await chatFacade.ask('Notice?', null);

    expect(chatApi.startConversation).toHaveBeenCalledWith(
      'Notice?',
      FAST.id,
      null,
    );
    expect(chatModelsFacade.modelId()).toBe(ADVANCED.id);
  });

  it('asks with the model the user chose', async () => {
    await chatModelsFacade.load();
    chatModelsFacade.select(ADVANCED.id);

    await chatFacade.ask('Notice?', null);

    expect(chatApi.startConversation).toHaveBeenCalledWith(
      'Notice?',
      ADVANCED.id,
      null,
    );
  });

  it('continues an opened conversation with its model', async () => {
    await chatModelsFacade.load();

    await chatFacade.open(CONVERSATION_ID);

    expect(chatModelsFacade.modelId()).toBe(ADVANCED.id);
  });

  it('answers a new conversation with the default model again', async () => {
    await chatModelsFacade.load();
    await chatFacade.open(CONVERSATION_ID);

    await chatFacade.open(null);

    expect(chatModelsFacade.modelId()).toBe(FAST.id);
  });

  it('deletes and closes the open conversation', async () => {
    await chatFacade.open(CONVERSATION_ID);

    await chatFacade.delete(CONVERSATION_ID);

    expect(chatApi.deleteConversation).toHaveBeenCalledWith(CONVERSATION_ID);
    expect(chatFacade.conversationId()).toBeNull();
    expect(chatFacade.title()).toBeNull();
    expect(chatFacade.messages()).toEqual([]);
  });
});
