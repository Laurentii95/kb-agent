import { Injectable } from '@angular/core';
import * as z from 'zod';
import { ChatPage, ChatReply } from '#kb-agent/chat/data-access/chat';
import {
  BackendHttpService,
  NO_CONTENT,
} from '#kb-agent/shared/data-access/http';
import {
  ASK_QUESTION_CONFIRMATION_RESPONSE,
  ASK_QUESTION_RESPONSE,
  AskQuestionRequest,
} from './schemas/ask-question.schema';
import {
  GET_CONVERSATION_RESPONSE,
  GetConversationResponse,
} from './schemas/get-conversation.schema';
import {
  ConversationSort,
  SEARCH_CONVERSATIONS_RESPONSE,
  SearchConversationsRequest,
  SearchConversationsResponse,
} from './schemas/search-conversations.schema';
import {
  START_CONVERSATION_CONFIRMATION_RESPONSE,
  START_CONVERSATION_RESPONSE,
  StartConversationRequest,
} from './schemas/start-conversation.schema';

const CONVERSATIONS_ROUTE_GROUP = '/conversations';
const MOST_RECENT_FIRST: ConversationSort = 'UpdatedAtDesc';

const START_CONVERSATION_REPLY = z.union([
  START_CONVERSATION_RESPONSE,
  START_CONVERSATION_CONFIRMATION_RESPONSE,
]);

const ASK_QUESTION_REPLY = z.union([
  ASK_QUESTION_RESPONSE,
  ASK_QUESTION_CONFIRMATION_RESPONSE,
]);

/**
 * Calls the endpoints of the backend conversations route group.
 */
@Injectable({ providedIn: 'root' })
export class ConversationsApiService extends BackendHttpService {
  constructor() {
    super(CONVERSATIONS_ROUTE_GROUP);
  }

  /**
   * Searches the conversations of the signed-in user, most recently updated first.
   *
   * @param search A text the titles contain, or `null` for every conversation.
   * @param page The page to return.
   * @returns The page of conversations found.
   */
  public searchConversations(
    search: string | null,
    page: ChatPage,
  ): Promise<SearchConversationsResponse> {
    const request: SearchConversationsRequest = { search };
    return this.post('/search', request, SEARCH_CONVERSATIONS_RESPONSE, {
      ...page,
      sort: MOST_RECENT_FIRST,
    });
  }

  /**
   * Reads a conversation of the signed-in user with its messages and the model it continues with.
   *
   * @param conversationId The conversation.
   * @returns The conversation; rejects with an `ApiProblemError` when it does not exist.
   */
  public getConversation(
    conversationId: string,
  ): Promise<GetConversationResponse> {
    return this.get(`/${conversationId}`, GET_CONVERSATION_RESPONSE);
  }

  /**
   * Starts a conversation with a first question, and waits for the answer or for the cost to confirm.
   *
   * @param question The question.
   * @param modelId The model chosen to answer, or `null` for the default model.
   * @param confirmedAgentRequestId The paused request of the same question whose cost the user confirmed, or `null`.
   * @returns The new conversation's question and answer, or the cost to confirm, with no conversation started.
   */
  public async startConversation(
    question: string,
    modelId: string | null,
    confirmedAgentRequestId: string | null,
  ): Promise<ChatReply> {
    const request: StartConversationRequest = {
      question,
      confirmedAgentRequestId,
      modelId,
    };
    return this._replyOf(
      await this.post('', request, START_CONVERSATION_REPLY),
    );
  }

  /**
   * Asks a question in a conversation of the signed-in user, and waits for the answer or for the cost to confirm.
   *
   * @param conversationId The conversation.
   * @param question The question.
   * @param modelId The model chosen to answer, or `null` for the model of the conversation.
   * @param confirmedAgentRequestId The paused request of the same question whose cost the user confirmed, or `null`.
   * @returns The question and its answer, or the cost to confirm.
   */
  public async askQuestion(
    conversationId: string,
    question: string,
    modelId: string | null,
    confirmedAgentRequestId: string | null,
  ): Promise<ChatReply> {
    const request: AskQuestionRequest = {
      question,
      confirmedAgentRequestId,
      modelId,
    };
    return this._replyOf(
      await this.post(`/${conversationId}/ask`, request, ASK_QUESTION_REPLY),
    );
  }

  /**
   * Deletes a conversation of the signed-in user with its messages.
   *
   * @param conversationId The conversation.
   * @returns Resolves when the conversation is deleted.
   */
  public deleteConversation(conversationId: string): Promise<void> {
    return this.delete(`/${conversationId}`, NO_CONTENT);
  }

  private _replyOf(
    response: z.output<typeof START_CONVERSATION_REPLY>,
  ): ChatReply {
    return 'agentRequestId' in response
      ? { kind: 'confirmationRequired', confirmation: response }
      : { kind: 'answered', turn: response };
  }
}
