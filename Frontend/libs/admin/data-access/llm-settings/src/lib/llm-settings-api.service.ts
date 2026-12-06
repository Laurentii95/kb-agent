import { Injectable } from '@angular/core';
import {
  BackendHttpService,
  NO_CONTENT,
} from '#kb-agent/shared/data-access/http';
import {
  GET_LLM_SETTINGS_RESPONSE,
  GetLlmSettingsResponse,
  LlmProvider,
} from './schemas/get-llm-settings.schema';
import { SetLlmProviderKeyRequest } from './schemas/set-llm-provider-key.schema';
import { UpdateLlmSettingsRequest } from './schemas/update-llm-settings.schema';

const LLM_SETTINGS_ROUTE_GROUP = '/admin/llm-settings';

/**
 * Calls the endpoints of the backend LLM settings route group.
 */
@Injectable({ providedIn: 'root' })
export class LlmSettingsApiService extends BackendHttpService {
  constructor() {
    super(LLM_SETTINGS_ROUTE_GROUP);
  }

  /**
   * Reads the LLM settings of the current tenant.
   *
   * @returns The providers with their key state, the usable models and the default model.
   */
  public getLlmSettings(): Promise<GetLlmSettingsResponse> {
    return this.get('', GET_LLM_SETTINGS_RESPONSE);
  }

  /**
   * Replaces the enabled models and the default model of the current tenant.
   *
   * @param request The enabled models, and the default model among them or `null` when none is enabled.
   * @returns Resolves when the settings are saved.
   */
  public updateLlmSettings(request: UpdateLlmSettingsRequest): Promise<void> {
    return this.put('', request, NO_CONTENT);
  }

  /**
   * Verifies and stores the API key of a provider for the current tenant.
   *
   * @param provider The provider the key belongs to.
   * @param request The API key, with the paid tier confirmation of the owner.
   * @returns Resolves when the key is stored.
   */
  public setLlmProviderKey(
    provider: LlmProvider,
    request: SetLlmProviderKeyRequest,
  ): Promise<void> {
    return this.put(`/provider-keys/${provider}`, request, NO_CONTENT);
  }

  /**
   * Removes the API key of a provider from the current tenant.
   *
   * @param provider The provider whose key is removed.
   * @returns Resolves when the key is removed.
   */
  public removeLlmProviderKey(provider: LlmProvider): Promise<void> {
    return this.delete(`/provider-keys/${provider}`, NO_CONTENT);
  }
}
