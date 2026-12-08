import {
  contractMismatches,
  INTERNAL_API_DOCUMENT,
} from '#kb-agent/shared/util/api-contract';
import {
  ASK_QUESTION_CONFIRMATION_RESPONSE,
  ASK_QUESTION_REQUEST,
  ASK_QUESTION_RESPONSE,
} from './schemas/ask-question.schema';
import { GET_CONVERSATION_RESPONSE } from './schemas/get-conversation.schema';
import {
  SEARCH_CONVERSATIONS_REQUEST,
  SEARCH_CONVERSATIONS_RESPONSE,
} from './schemas/search-conversations.schema';
import {
  START_CONVERSATION_CONFIRMATION_RESPONSE,
  START_CONVERSATION_REQUEST,
  START_CONVERSATION_RESPONSE,
} from './schemas/start-conversation.schema';

describe('Conversations contract', () => {
  it('matches the internal API document', () => {
    expect(
      contractMismatches(INTERNAL_API_DOCUMENT, 'Conversations', {
        SearchConversations: {
          request: SEARCH_CONVERSATIONS_REQUEST,
          response: SEARCH_CONVERSATIONS_RESPONSE,
        },
        GetConversation: { response: GET_CONVERSATION_RESPONSE },
        StartConversation: {
          request: START_CONVERSATION_REQUEST,
          response: START_CONVERSATION_RESPONSE,
          accepted: START_CONVERSATION_CONFIRMATION_RESPONSE,
        },
        AskQuestion: {
          request: ASK_QUESTION_REQUEST,
          response: ASK_QUESTION_RESPONSE,
          accepted: ASK_QUESTION_CONFIRMATION_RESPONSE,
        },
        DeleteConversation: {},
      }),
    ).toEqual([]);
  });
});
