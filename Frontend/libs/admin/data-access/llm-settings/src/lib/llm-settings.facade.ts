import { Injectable, Signal, signal } from '@angular/core';
import { LlmSettingsApiService } from './llm-settings-api.service';
import {
  GetLlmSettingsResponse,
  LlmProvider,
} from './schemas/get-llm-settings.schema';

/**
 * The LLM settings of the current tenant: every provider with the state of its key, the models of the providers with
 * a key, the default model, and whether the signed-in user may manage the keys.
 */
export type LlmSettings = GetLlmSettingsResponse;

/**
 * A provider of the LLM settings, with the state of its key.
 */
export type LlmProviderKey = LlmSettings['providerKeys'][number];

/**
 * A model of the catalog that the tenant can use.
 */
export type LlmModel = LlmSettings['models'][number];

/**
 * The LLM settings of the current tenant, with the management of the provider keys and of the default model.
 */
@Injectable({ providedIn: 'root' })
export class LlmSettingsFacade {
  /**
   * The settings last loaded, or `null` before the first load.
   */
  public readonly settings: Signal<LlmSettings | null>;

  private readonly _settings = signal<LlmSettings | null>(null);

  constructor(private readonly _llmSettingsApiService: LlmSettingsApiService) {
    this.settings = this._settings.asReadonly();
  }

  /**
   * Loads the settings of the current tenant.
   *
   * @returns Resolves when the settings are loaded.
   */
  public async load(): Promise<void> {
    await this._load();
  }

  /**
   * Stores the API key of a provider, after the provider has accepted it, and reloads the settings.
   *
   * @param provider The provider the key belongs to.
   * @param apiKey The API key, as the user entered it.
   * @param paidTierConfirmed Whether the owner confirmed the key belongs to a paid project.
   * @returns Resolves when the key is stored; rejects with an `ApiProblemError` when the provider rejects the key or
   * cannot be reached.
   */
  public async setProviderKey(
    provider: LlmProvider,
    apiKey: string,
    paidTierConfirmed: boolean,
  ): Promise<void> {
    await this._llmSettingsApiService.setLlmProviderKey(provider, {
      apiKey,
      paidTierConfirmed,
    });
    await this._load();
  }

  /**
   * Removes the API key of a provider, and the default model when it belongs to that provider, then reloads the
   * settings.
   *
   * @param provider The provider whose key is removed.
   * @returns Resolves when the key is removed; rejects with an `ApiProblemError` when the backend refuses it.
   */
  public async removeProviderKey(provider: LlmProvider): Promise<void> {
    await this._llmSettingsApiService.removeLlmProviderKey(provider);
    await this._load();
  }

  /**
   * Saves the default model of the tenant and reloads the settings.
   *
   * @param modelId The model, among those the tenant can use, or `null` for none.
   * @returns Resolves when the model is saved; rejects with an `ApiProblemError` when the model cannot be used.
   */
  public async setDefaultModel(modelId: string | null): Promise<void> {
    await this._llmSettingsApiService.updateLlmSettings({
      defaultModelId: modelId,
    });
    await this._load();
  }

  private async _load(): Promise<void> {
    this._settings.set(await this._llmSettingsApiService.getLlmSettings());
  }
}
