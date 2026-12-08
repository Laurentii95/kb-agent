import { Component, computed } from '@angular/core';
import {
  MatFormField,
  MatLabel,
  MatPrefix,
} from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatOptgroup, MatOption } from '@angular/material/core';
import { MatSelect, MatSelectChange } from '@angular/material/select';
import { TranslatePipe } from '@ngx-translate/core';
import {
  CHAT_MODEL_CATEGORIES,
  ChatModel,
  ChatModelCategory,
  ChatModelsFacade,
} from '#kb-agent/chat/data-access/chat';

/**
 * The models of one category, in the order they are listed.
 */
interface ModelGroup {
  category: ChatModelCategory;
  models: readonly ChatModel[];
}

/**
 * The model that answers the next questions, chosen among the models the user can use, grouped by category; hidden
 * when the user can use no model.
 */
@Component({
  selector: 'kb-model-select',
  imports: [
    MatFormField,
    MatIcon,
    MatLabel,
    MatOptgroup,
    MatOption,
    MatPrefix,
    MatSelect,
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

  constructor(private readonly _chatModelsFacade: ChatModelsFacade) {}

  protected select(change: MatSelectChange<string>): void {
    this._chatModelsFacade.select(change.value);
  }
}
