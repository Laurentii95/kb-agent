import { Component, computed, input } from '@angular/core';
import { MatIcon } from '@angular/material/icon';
import { TranslatePipe } from '@ngx-translate/core';
import { ChatMessage } from '#kb-agent/chat/data-access/chat';
import { BadgeComponent } from '#kb-agent/shared/ui/badge';
import { MarkdownComponent } from '#kb-agent/shared/ui/markdown';

/**
 * A message of a conversation: a question of the user as plain text, or an answer rendered from markdown with the
 * documents it cites; a hidden answer shows only that its sources are no longer accessible.
 */
@Component({
  selector: 'kb-chat-message',
  imports: [BadgeComponent, MarkdownComponent, MatIcon, TranslatePipe],
  templateUrl: './chat-message.component.html',
  styleUrl: './chat-message.component.scss',
})
export class ChatMessageComponent {
  /**
   * The message.
   */
  public readonly message = input.required<ChatMessage>();

  protected readonly content = computed(() => this._message().content ?? '');

  private readonly _message = this.message;
}
