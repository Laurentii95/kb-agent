import { EnvironmentProviders, makeEnvironmentProviders } from '@angular/core';
import { ChatApiService } from '#kb-agent/chat/data-access/chat';
import { ConversationsApiService } from './conversations-api.service';

/**
 * Provides the backend of the chat over the internal API, for the applications whose users sign in.
 *
 * @returns The providers of the chat backend.
 */
export function provideInternalChatApi(): EnvironmentProviders {
  return makeEnvironmentProviders([
    { provide: ChatApiService, useExisting: ConversationsApiService },
  ]);
}
