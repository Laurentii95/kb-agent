import { Injectable } from '@angular/core';
import { ChatApiService, ChatPage } from '#kb-agent/chat/data-access/chat';
import {
  BackendHttpService,
  NO_CONTENT,
} from '#kb-agent/shared/data-access/http';
import {
  ASK_QUESTION_RESPONSE,
  AskQuestionRequest,
  AskQuestionResponse,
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
  START_CONVERSATION_RESPONSE,
  StartConversationRequest,
  StartConversationResponse,
} from './schemas/start-conversation.schema';

const CONVERSATIONS_ROUTE_GROUP = '/conversations';
const MOST_RECENT_FIRST: ConversationSort = 'UpdatedAtDesc';

/**
 * Calls the endpoints of the backend conversations route group: the backend of the chat over the internal API.
 */
@Injectable({ providedIn: 'root' })
export class ConversationsApiService
  extends BackendHttpService
  implements ChatApiService
{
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
   * Reads a conversation of the signed-in user with its messages.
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
   * Starts a conversation with a first question, and waits for the answer.
   *
   * @param question The question.
   * @returns The new conversation's question and answer.
   */
  public startConversation(
    question: string,
  ): Promise<StartConversationResponse> {
    const request: StartConversationRequest = { question };
    return this.post('', request, START_CONVERSATION_RESPONSE);
  }

  /**
   * Asks a question in a conversation of the signed-in user, and waits for the answer.
   *
   * @param conversationId The conversation.
   * @param question The question.
   * @returns The question and its answer.
   */
  public askQuestion(
    conversationId: string,
    question: string,
  ): Promise<AskQuestionResponse> {
    const request: AskQuestionRequest = { question };
    return this.post(`/${conversationId}/ask`, request, ASK_QUESTION_RESPONSE);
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
}
