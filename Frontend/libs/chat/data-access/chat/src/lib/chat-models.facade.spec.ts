import { TestBed } from '@angular/core/testing';
import { ChatApiService } from './chat-api.service';
import { ChatModelsFacade } from './chat-models.facade';
import { ChatModel } from './chat.models';

const FAST: ChatModel = {
  id: 'test-fast',
  provider: 'Anthropic',
  displayName: 'Test Fast',
  category: 'Fast',
  isDefault: false,
};
const BALANCED: ChatModel = {
  id: 'test-openai',
  provider: 'OpenAI',
  displayName: 'Test OpenAI',
  category: 'Balanced',
  isDefault: true,
};

describe('ChatModelsFacade', () => {
  let getModels: ReturnType<typeof vi.fn<ChatApiService['getModels']>>;
  let chatModelsFacade: ChatModelsFacade;

  beforeEach(() => {
    getModels = vi.fn<ChatApiService['getModels']>(() =>
      Promise.resolve([FAST, BALANCED]),
    );
    TestBed.configureTestingModule({
      providers: [{ provide: ChatApiService, useValue: { getModels } }],
    });
    chatModelsFacade = TestBed.inject(ChatModelsFacade);
  });

  it('has no model before the models are loaded', () => {
    expect(chatModelsFacade.models()).toEqual([]);
    expect(chatModelsFacade.modelId()).toBeNull();
  });

  it('answers with the default model once the models are loaded', async () => {
    await chatModelsFacade.load();

    expect(chatModelsFacade.models()).toEqual([FAST, BALANCED]);
    expect(chatModelsFacade.modelId()).toBe(BALANCED.id);
  });

  it('answers with the model the user chose', async () => {
    await chatModelsFacade.load();

    chatModelsFacade.select(FAST.id);

    expect(chatModelsFacade.modelId()).toBe(FAST.id);
  });

  it('answers with the default model again once the choice is cleared', async () => {
    await chatModelsFacade.load();
    chatModelsFacade.select(FAST.id);

    chatModelsFacade.select(null);

    expect(chatModelsFacade.modelId()).toBe(BALANCED.id);
  });

  it('has no model when the user can use none', async () => {
    getModels.mockResolvedValue([]);

    await chatModelsFacade.load();

    expect(chatModelsFacade.modelId()).toBeNull();
  });
});
