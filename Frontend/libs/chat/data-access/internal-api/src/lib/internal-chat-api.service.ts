import { Injectable } from '@angular/core';
import {
  ChatApiService,
  ChatConversation,
  ChatConversationPage,
  ChatModel,
  ChatPage,
  ChatReply,
} from '#kb-agent/chat/data-access/chat';
import { ConversationsApiService } from './conversations-api.service';
import { LlmModelsApiService } from './llm-models-api.service';

/**
 * The backend of the chat over the internal API, for the applications whose users sign in.
 */
@Injectable({ providedIn: 'root' })
export class InternalChatApiService implements ChatApiService {
  constructor(
    private readonly _conversationsApiService: ConversationsApiService,
    private readonly _llmModelsApiService: LlmModelsApiService,
  ) {}

  /** {@inheritDoc ChatApiService.getModels} */
  public async getModels(): Promise<readonly ChatModel[]> {
    return (await this._llmModelsApiService.searchLlmModels()).items;
  }

  /** {@inheritDoc ChatApiService.searchConversations} */
  public searchConversations(
    search: string | null,
    page: ChatPage,
  ): Promise<ChatConversationPage> {
    return this._conversationsApiService.searchConversations(search, page);
  }

  /** {@inheritDoc ChatApiService.getConversation} */
  public getConversation(conversationId: string): Promise<ChatConversation> {
    return this._conversationsApiService.getConversation(conversationId);
  }

  /** {@inheritDoc ChatApiService.startConversation} */
  public startConversation(
    question: string,
    modelId: string | null,
    confirmedAgentRequestId: string | null,
  ): Promise<ChatReply> {
    return this._conversationsApiService.startConversation(
      question,
      modelId,
      confirmedAgentRequestId,
    );
  }

  /** {@inheritDoc ChatApiService.askQuestion} */
  public askQuestion(
    conversationId: string,
    question: string,
    modelId: string | null,
    confirmedAgentRequestId: string | null,
  ): Promise<ChatReply> {
    return this._conversationsApiService.askQuestion(
      conversationId,
      question,
      modelId,
      confirmedAgentRequestId,
    );
  }

  /** {@inheritDoc ChatApiService.deleteConversation} */
  public deleteConversation(conversationId: string): Promise<void> {
    return this._conversationsApiService.deleteConversation(conversationId);
  }
}
