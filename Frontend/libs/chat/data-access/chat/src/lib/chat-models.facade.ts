import { computed, Injectable, Signal, signal } from '@angular/core';
import { ChatApiService } from './chat-api.service';
import { ChatModel } from './chat.models';

/**
 * The models the current user can use in the chat, and the one that answers the next question: the model chosen by
 * the user, or else the model of the open conversation, or else the default model.
 */
@Injectable({ providedIn: 'root' })
export class ChatModelsFacade {
  /**
   * The models the user can use, from the fastest to the most capable.
   */
  public readonly models: Signal<readonly ChatModel[]>;

  /**
   * The model that answers the next question, or `null` when the user can use no model.
   */
  public readonly modelId: Signal<string | null>;

  private readonly _models = signal<readonly ChatModel[]>([]);
  private readonly _modelId = signal<string | null>(null);

  constructor(private readonly _chatApiService: ChatApiService) {
    this.models = this._models.asReadonly();
    this.modelId = computed(
      () =>
        this._modelId() ??
        this._models().find((model) => model.isDefault)?.id ??
        null,
    );
  }

  /**
   * Loads the models the user can use.
   *
   * @returns Resolves when the models are loaded.
   */
  public async load(): Promise<void> {
    this._models.set(await this._chatApiService.getModels());
  }

  /**
   * Chooses the model that answers the next questions.
   *
   * @param modelId The model, or `null` for the default model.
   */
  public select(modelId: string | null): void {
    this._modelId.set(modelId);
  }
}
