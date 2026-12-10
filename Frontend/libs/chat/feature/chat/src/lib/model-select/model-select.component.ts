import { Component, computed } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { MatMenu, MatMenuItem, MatMenuTrigger } from '@angular/material/menu';
import { TranslatePipe } from '@ngx-translate/core';
import {
  CHAT_MODEL_CATEGORIES,
  ChatModel,
  ChatModelCategory,
  ChatModelsFacade,
} from '#kb-agent/chat/data-access/chat';
import { ProviderLogoPipe } from '#kb-agent/shared/ui/provider-logo';

/**
 * The models of one category, in the order they are listed.
 */
interface ModelGroup {
  category: ChatModelCategory;
  models: readonly ChatModel[];
}

/**
 * The model that answers the next questions, shown on a button that opens the models the user can use, grouped by
 * category, to choose another; hidden when the user can use no model.
 */
@Component({
  selector: 'kb-model-select',
  imports: [
    MatButton,
    MatIcon,
    MatMenu,
    MatMenuItem,
    MatMenuTrigger,
    ProviderLogoPipe,
    TranslatePipe,
  ],
  templateUrl: './model-select.component.html',
  styleUrl: './model-select.component.scss',
})
export class ModelSelectComponent {
  protected readonly modelId = this._chatModelsFacade.modelId;
  protected readonly groups = computed<readonly ModelGroup[]>(() =>
    CHAT_MODEL_CATEGORIES.map((category) => ({
      category,
      models: this._chatModelsFacade
        .models()
        .filter((model) => model.category === category),
    })).filter((group) => group.models.length > 0),
  );
  protected readonly selectedModel = computed(() =>
    this._chatModelsFacade
      .models()
      .find((model) => model.id === this._chatModelsFacade.modelId()),
  );

  constructor(private readonly _chatModelsFacade: ChatModelsFacade) {}

  protected select(modelId: string): void {
    this._chatModelsFacade.select(modelId);
  }
}
