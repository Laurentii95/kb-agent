import { BreakpointObserver, Breakpoints } from '@angular/cdk/layout';
import { Component, computed, OnInit } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { MatButton } from '@angular/material/button';
import { MatCard } from '@angular/material/card';
import { MatIcon } from '@angular/material/icon';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { map } from 'rxjs';
import { ChatFacade, ChatModelsFacade } from '#kb-agent/chat/data-access/chat';
import {
  CHAT_PATHS,
  CONVERSATION_ID_PARAM,
} from '#kb-agent/chat/feature/chat/routing';
import { PageHeaderComponent } from '#kb-agent/shared/ui/page-header';
import { ChatThreadComponent } from '../chat-thread/chat-thread.component';
import { ConversationListComponent } from '../conversation-list/conversation-list.component';

/**
 * The chat page: the conversations of the user next to the open one, whose identifier is in the URL, so a reload or
 * a shared link reopens it, with the models the user can choose. On handsets the list is shown only before a
 * conversation is opened.
 */
@Component({
  selector: 'kb-chat',
  imports: [
    ChatThreadComponent,
    ConversationListComponent,
    MatButton,
    MatCard,
    MatIcon,
    PageHeaderComponent,
    TranslatePipe,
  ],
  templateUrl: './chat.component.html',
  styleUrl: './chat.component.scss',
})
export class ChatComponent implements OnInit {
  protected readonly handset = toSignal(
    this._breakpointObserver
      .observe(Breakpoints.Handset)
      .pipe(map((state) => state.matches)),
    { initialValue: false },
  );
  protected readonly showList = computed(
    () => !this._handset() || this._chatFacade.conversationId() === null,
  );

  private readonly _handset = this.handset;

  constructor(
    private readonly _chatFacade: ChatFacade,
    private readonly _chatModelsFacade: ChatModelsFacade,
    private readonly _breakpointObserver: BreakpointObserver,
    private readonly _router: Router,
    route: ActivatedRoute,
  ) {
    route.paramMap
      .pipe(takeUntilDestroyed())
      .subscribe(
        (params) => void this._open(params.get(CONVERSATION_ID_PARAM)),
      );
  }

  public ngOnInit(): void {
    void this._chatFacade.searchConversations('').catch(() => undefined);
    void this._chatModelsFacade.load().catch(() => undefined);
  }

  protected startConversation(): void {
    void this._router.navigateByUrl(CHAT_PATHS.chat);
  }

  private async _open(conversationId: string | null): Promise<void> {
    await this._chatFacade
      .open(conversationId)
      .catch(() => this._router.navigateByUrl(CHAT_PATHS.chat));
  }
}
