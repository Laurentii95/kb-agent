import {
  afterRenderEffect,
  Component,
  computed,
  ElementRef,
  viewChild,
} from '@angular/core';
import { MatIcon } from '@angular/material/icon';
import { MatProgressSpinner } from '@angular/material/progress-spinner';
import { TranslatePipe } from '@ngx-translate/core';
import { ChatFacade, ChatMessage } from '#kb-agent/chat/data-access/chat';
import { ChatMessageComponent } from '../chat-message/chat-message.component';
import { QuestionFormComponent } from '../question-form/question-form.component';

const PENDING_MESSAGE_ID = 'pending';

/**
 * The open conversation: its messages, scrolled to the latest, the question waiting for its answer while the
 * assistant searches the documents, and the form of the next question.
 */
@Component({
  selector: 'kb-chat-thread',
  imports: [
    ChatMessageComponent,
    MatIcon,
    MatProgressSpinner,
    QuestionFormComponent,
    TranslatePipe,
  ],
  templateUrl: './chat-thread.component.html',
  styleUrl: './chat-thread.component.scss',
  host: { class: 'flex flex-col' },
})
export class ChatThreadComponent {
  protected readonly messages = this._chatFacade.messages;
  protected readonly loading = this._chatFacade.loadingMessages;
  protected readonly pendingMessage = computed(() =>
    this._pendingMessageOf(this._chatFacade.pendingQuestion()),
  );

  private readonly _pendingMessage = this.pendingMessage;
  private readonly _messageLog =
    viewChild.required<ElementRef<HTMLElement>>('messageLog');

  constructor(private readonly _chatFacade: ChatFacade) {
    afterRenderEffect(() => {
      this._chatFacade.messages();
      this._pendingMessage();
      this._scrollToLatest();
    });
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
