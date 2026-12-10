import {
  afterRenderEffect,
  Component,
  computed,
  ElementRef,
  viewChild,
} from '@angular/core';
import { MatIconButton } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIcon } from '@angular/material/icon';
import { MatProgressSpinner } from '@angular/material/progress-spinner';
import { MatTooltip } from '@angular/material/tooltip';
import { Router } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { ChatFacade, ChatMessage } from '#kb-agent/chat/data-access/chat';
import { CHAT_PATHS } from '#kb-agent/chat/feature/chat/routing';
import { ChatMessageComponent } from '../chat-message/chat-message.component';
import { DeleteConversationDialogComponent } from '../delete-conversation-dialog/delete-conversation-dialog.component';
import { QuestionFormComponent } from '../question-form/question-form.component';

const PENDING_MESSAGE_ID = 'pending';

/**
 * The open conversation: its title, with the deletion of the conversation after a confirmation, its messages, scrolled
 * to the latest, the question waiting for its answer while the assistant searches the documents, and the form of the
 * next question.
 */
@Component({
  selector: 'kb-chat-thread',
  imports: [
    ChatMessageComponent,
    MatIcon,
    MatIconButton,
    MatProgressSpinner,
    MatTooltip,
    QuestionFormComponent,
    TranslatePipe,
  ],
  templateUrl: './chat-thread.component.html',
  styleUrl: './chat-thread.component.scss',
  host: { class: 'flex flex-col' },
})
export class ChatThreadComponent {
  protected readonly conversationTitle = this._chatFacade.title;
  protected readonly messages = this._chatFacade.messages;
  protected readonly loading = this._chatFacade.loadingMessages;
  protected readonly pendingMessage = computed(() =>
    this._pendingMessageOf(this._chatFacade.pendingQuestion()),
  );

  private readonly _pendingMessage = this.pendingMessage;
  private readonly _messageLog =
    viewChild.required<ElementRef<HTMLElement>>('messageLog');

  constructor(
    private readonly _chatFacade: ChatFacade,
    private readonly _dialog: MatDialog,
    private readonly _router: Router,
  ) {
    afterRenderEffect(() => {
      this._chatFacade.messages();
      this._pendingMessage();
      this._scrollToLatest();
    });
  }

  protected async delete(): Promise<void> {
    const conversationId = this._chatFacade.conversationId();
    const title = this._chatFacade.title();
    if (conversationId === null || title === null) {
      return;
    }
    const confirmed: unknown = await firstValueFrom(
      this._dialog
        .open(DeleteConversationDialogComponent, { data: title })
        .afterClosed(),
    );
    if (confirmed !== true) {
      return;
    }
    await this._chatFacade.delete(conversationId).then(
      () => this._router.navigateByUrl(CHAT_PATHS.chat),
      () => false,
    );
  }

  private _pendingMessageOf(question: string | null): ChatMessage | null {
    if (question === null) {
      return null;
    }
    return {
      id: PENDING_MESSAGE_ID,
      role: 'User',
      content: question,
      hidden: false,
      citations: [],
      createdAt: '',
    };
  }

  private _scrollToLatest(): void {
    const log = this._messageLog().nativeElement;
    log.scrollTop = log.scrollHeight;
  }
}
