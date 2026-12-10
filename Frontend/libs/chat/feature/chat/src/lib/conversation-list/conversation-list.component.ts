import { Component, computed } from '@angular/core';
import { MatButton } from '@angular/material/button';
import {
  MatFormField,
  MatLabel,
  MatPrefix,
} from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import {
  ChatConversationSummary,
  ChatFacade,
} from '#kb-agent/chat/data-access/chat';
import { conversationPath } from '#kb-agent/chat/feature/chat/routing';
import { groupByPeriod } from './conversation-groups';

/**
 * The conversations of the user, most recently updated first and grouped by the period of their last update, searched
 * by title: each one opens its page.
 */
@Component({
  selector: 'kb-conversation-list',
  imports: [
    MatButton,
    MatFormField,
    MatIcon,
    MatInput,
    MatLabel,
    MatPrefix,
    RouterLink,
    TranslatePipe,
  ],
  templateUrl: './conversation-list.component.html',
  styleUrl: './conversation-list.component.scss',
  host: { class: 'flex flex-col gap-2 p-2' },
})
export class ConversationListComponent {
  protected readonly groups = computed(() =>
    groupByPeriod(this._chatFacade.conversations(), new Date()),
  );
  protected readonly hasMore = this._chatFacade.hasMoreConversations;
  protected readonly search = this._chatFacade.search;
  protected readonly loading = this._chatFacade.loadingConversations;
  protected readonly conversationId = this._chatFacade.conversationId;

  constructor(private readonly _chatFacade: ChatFacade) {}

  protected path(conversation: ChatConversationSummary): string {
    return conversationPath(conversation.id);
  }

  protected searchConversations(event: Event, text: string): void {
    event.preventDefault();
    void this._chatFacade.searchConversations(text).catch(() => undefined);
  }

  protected showMore(): void {
    void this._chatFacade.showMoreConversations().catch(() => undefined);
  }
}
