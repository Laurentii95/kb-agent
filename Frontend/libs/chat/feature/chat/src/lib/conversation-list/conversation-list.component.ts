import { Component } from '@angular/core';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import {
  MatFormField,
  MatLabel,
  MatPrefix,
} from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { MatTooltip } from '@angular/material/tooltip';
import { Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import {
  ChatConversationSummary,
  ChatFacade,
} from '#kb-agent/chat/data-access/chat';
import {
  CHAT_PATHS,
  conversationPath,
} from '#kb-agent/chat/feature/chat/routing';
import { DeleteConversationDialogComponent } from '../delete-conversation-dialog/delete-conversation-dialog.component';

/**
 * The conversations of the user, most recently updated first, searched by title: each one opens its page, and can be
 * deleted after a confirmation.
 */
@Component({
  selector: 'kb-conversation-list',
  imports: [
    MatButton,
    MatFormField,
    MatIcon,
    MatIconButton,
    MatInput,
    MatLabel,
    MatPrefix,
    MatTooltip,
    RouterLink,
    TranslatePipe,
  ],
  templateUrl: './conversation-list.component.html',
  styleUrl: './conversation-list.component.scss',
  host: { class: 'flex flex-col gap-2 p-2' },
})
export class ConversationListComponent {
  protected readonly conversations = this._chatFacade.conversations;
  protected readonly hasMore = this._chatFacade.hasMoreConversations;
  protected readonly search = this._chatFacade.search;
  protected readonly loading = this._chatFacade.loadingConversations;
  protected readonly conversationId = this._chatFacade.conversationId;

  constructor(
    private readonly _chatFacade: ChatFacade,
    private readonly _dialog: MatDialog,
    private readonly _router: Router,
  ) {}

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

  protected async delete(conversation: ChatConversationSummary): Promise<void> {
    const confirmed: unknown = await firstValueFrom(
      this._dialog
        .open(DeleteConversationDialogComponent, { data: conversation })
        .afterClosed(),
    );
    if (confirmed !== true) {
      return;
    }
    const wasOpen = this._chatFacade.conversationId() === conversation.id;
    await this._chatFacade.delete(conversation.id).then(
      () => (wasOpen ? this._router.navigateByUrl(CHAT_PATHS.chat) : true),
      () => false,
    );
  }
}
