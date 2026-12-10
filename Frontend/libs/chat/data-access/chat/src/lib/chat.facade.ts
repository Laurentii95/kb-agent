import { computed, Injectable, Signal, signal } from '@angular/core';
import { ChatApiService } from './chat-api.service';
import { ChatModelsFacade } from './chat-models.facade';
import {
  ChatAskOutcome,
  ChatConversationSummary,
  ChatMessage,
  ChatTurn,
} from './chat.models';

const CONVERSATIONS_PAGE_SIZE = 30;

/**
 * The chat of the current user: the list of their conversations, the open conversation with its messages, and the
 * questions asked to the assistant, answered by the model of the conversation unless the user chooses another.
 */
@Injectable({ providedIn: 'root' })
export class ChatFacade {
  /**
   * The conversations found by the current search, most recently updated first.
   */
  public readonly conversations: Signal<readonly ChatConversationSummary[]>;

  /**
   * Whether the search found more conversations than the ones listed.
   */
  public readonly hasMoreConversations: Signal<boolean>;

  /**
   * The text the titles of the listed conversations contain; empty for every conversation.
   */
  public readonly search: Signal<string>;

  /**
   * Whether conversations are being loaded.
   */
  public readonly loadingConversations: Signal<boolean>;

  /**
   * The open conversation, or `null` before the first question of a new one.
   */
  public readonly conversationId: Signal<string | null>;

  /**
   * The title of the open conversation, or `null` before the first question of a new one and while it is loaded.
   */
  public readonly title: Signal<string | null>;

  /**
   * The messages of the open conversation, in the order they were written.
   */
  public readonly messages: Signal<readonly ChatMessage[]>;

  /**
   * Whether the messages of the open conversation are being loaded.
   */
  public readonly loadingMessages: Signal<boolean>;

  /**
   * The question waiting for its answer, or `null` when none is.
   */
  public readonly pendingQuestion: Signal<string | null>;

  private readonly _conversations = signal<readonly ChatConversationSummary[]>(
    [],
  );
  private readonly _totalCount = signal(0);
  private readonly _search = signal('');
  private readonly _loadingConversations = signal(false);
  private readonly _conversationId = signal<string | null>(null);
  private readonly _title = signal<string | null>(null);
  private readonly _messages = signal<readonly ChatMessage[]>([]);
  private readonly _loadingMessages = signal(false);
  private readonly _pendingQuestion = signal<string | null>(null);

  constructor(
    private readonly _chatApiService: ChatApiService,
    private readonly _chatModelsFacade: ChatModelsFacade,
  ) {
    this.conversations = this._conversations.asReadonly();
    this.hasMoreConversations = computed(
      () => this._conversations().length < this._totalCount(),
    );
    this.search = this._search.asReadonly();
    this.loadingConversations = this._loadingConversations.asReadonly();
    this.conversationId = this._conversationId.asReadonly();
    this.title = this._title.asReadonly();
    this.messages = this._messages.asReadonly();
    this.loadingMessages = this._loadingMessages.asReadonly();
    this.pendingQuestion = this._pendingQuestion.asReadonly();
  }

  /**
   * Lists the first conversations whose title contains a text.
   *
   * @param search The text; empty for every conversation.
   * @returns Resolves when the conversations are listed.
   */
  public async searchConversations(search: string): Promise<void> {
    this._search.set(search.trim());
    this._conversations.set([]);
    await this._loadConversations();
  }

  /**
   * Adds the next conversations found by the current search to the list.
   *
   * @returns Resolves when the conversations are listed.
   */
  public async showMoreConversations(): Promise<void> {
    await this._loadConversations();
  }

  /**
   * Opens a conversation with its messages, or a new one with none; an open conversation is not read again.
   *
   * @param conversationId The conversation, or `null` for a new one.
   * @returns Resolves when the messages are loaded; rejects when the conversation cannot be read.
   */
  public async open(conversationId: string | null): Promise<void> {
    if (conversationId !== null && conversationId === this._conversationId()) {
      return;
    }
    this._conversationId.set(conversationId);
    this._title.set(null);
    this._messages.set([]);
    this._chatModelsFacade.select(null);
    if (conversationId !== null) {
      await this._loadMessages(conversationId);
    }
  }

  /**
   * Asks a question in the open conversation, or starts a conversation with it, with the model that answers the next
   * question, and waits for the answer; a question the assistant pauses on adds nothing until the user confirms its
   * cost and asks it again.
   *
   * @param question The question.
   * @param confirmedAgentRequestId The paused request of the same question whose cost the user confirmed, or `null`.
   * @returns The conversation the question was answered in, or the cost to confirm.
   */
  public async ask(
    question: string,
    confirmedAgentRequestId: string | null,
  ): Promise<ChatAskOutcome> {
    const conversationId = this._conversationId();
    const modelId = this._chatModelsFacade.modelId();
    this._pendingQuestion.set(question);
    try {
      const reply =
        conversationId === null
          ? await this._chatApiService.startConversation(
              question,
              modelId,
              confirmedAgentRequestId,
            )
          : await this._chatApiService.askQuestion(
              conversationId,
              question,
              modelId,
              confirmedAgentRequestId,
            );
      if (reply.kind === 'confirmationRequired') {
        return reply;
      }
      this._addTurn(conversationId, reply.turn);
      return { kind: 'answered', conversationId: reply.turn.conversationId };
    } finally {
      this._pendingQuestion.set(null);
    }
  }

  /**
   * Deletes a conversation, and closes it when it is open.
   *
   * @param conversationId The conversation.
   * @returns Resolves when the conversation is deleted.
   */
  public async delete(conversationId: string): Promise<void> {
    await this._chatApiService.deleteConversation(conversationId);
    this._removeFromList(conversationId);
    this._totalCount.update((count) => count - 1);
    if (this._conversationId() === conversationId) {
      this._conversationId.set(null);
      this._title.set(null);
      this._messages.set([]);
      this._chatModelsFacade.select(null);
    }
  }

  private async _loadConversations(): Promise<void> {
    const search = this._search();
    this._loadingConversations.set(true);
    try {
      const page = await this._chatApiService.searchConversations(
        search === '' ? null : search,
        {
          offset: this._conversations().length,
          limit: CONVERSATIONS_PAGE_SIZE,
        },
      );
      this._conversations.update((listed) => [...listed, ...page.items]);
      this._totalCount.set(page.totalCount);
    } finally {
      this._loadingConversations.set(false);
    }
  }

  private async _loadMessages(conversationId: string): Promise<void> {
    this._loadingMessages.set(true);
    try {
      const conversation =
        await this._chatApiService.getConversation(conversationId);
      if (this._conversationId() === conversationId) {
        this._title.set(conversation.title);
        this._messages.set(conversation.messages);
        this._chatModelsFacade.select(conversation.modelId);
      }
    } finally {
      this._loadingMessages.set(false);
    }
  }

  private _addTurn(askedIn: string | null, turn: ChatTurn): void {
    if (this._conversationId() === askedIn) {
      this._conversationId.set(turn.conversationId);
      this._title.set(turn.title);
      this._chatModelsFacade.select(turn.modelId);
      this._messages.update((messages) => [
        ...messages,
        turn.question,
        turn.answer,
      ]);
    }
    const listed = this._conversations().find(
      (conversation) => conversation.id === turn.conversationId,
    );
    if (listed === undefined) {
      this._totalCount.update((count) => count + 1);
    }
    this._removeFromList(turn.conversationId);
    this._conversations.update((conversations) => [
      {
        id: turn.conversationId,
        title: turn.title,
        createdAt: listed?.createdAt ?? turn.question.createdAt,
        updatedAt: turn.answer.createdAt,
      },
      ...conversations,
    ]);
  }

  private _removeFromList(conversationId: string): void {
    this._conversations.update((conversations) =>
      conversations.filter(
        (conversation) => conversation.id !== conversationId,
      ),
    );
  }
}
