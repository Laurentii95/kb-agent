import { Component, OnInit, signal } from '@angular/core';
import { MatCard, MatCardContent } from '@angular/material/card';
import { MatDivider } from '@angular/material/divider';
import { TranslatePipe } from '@ngx-translate/core';
import {
  LlmSettingsFacade,
  UsageLimitFacade,
} from '#kb-agent/admin/data-access/llm-settings';
import { PageHeaderComponent } from '#kb-agent/shared/ui/page-header';
import { LlmModelsComponent } from '../llm-models/llm-models.component';
import { LlmProviderKeysComponent } from '../llm-provider-keys/llm-provider-keys.component';
import { UsageLimitComponent } from '../usage-limit/usage-limit.component';

/**
 * The LLM settings of the tenant: the API keys of the providers, the enabled models with the default model, and the monthly usage limit.
 * The card shakes when a change fails.
 */
@Component({
  selector: 'kb-llm-settings',
  imports: [
    LlmModelsComponent,
    LlmProviderKeysComponent,
    MatCard,
    MatCardContent,
    MatDivider,
    PageHeaderComponent,
    TranslatePipe,
    UsageLimitComponent,
  ],
  templateUrl: './llm-settings.component.html',
})
export class LlmSettingsComponent implements OnInit {
  protected readonly settings = this._llmSettingsFacade.settings;
  protected readonly usageLimit = this._usageLimitFacade.usageLimit;
  protected readonly shaking = signal(false);

  constructor(
    private readonly _llmSettingsFacade: LlmSettingsFacade,
    private readonly _usageLimitFacade: UsageLimitFacade,
  ) {}

  public async ngOnInit(): Promise<void> {
    await Promise.all([
      this._llmSettingsFacade.load(),
      this._usageLimitFacade.load(),
    ]);
  }

  protected shake(): void {
    this.shaking.set(true);
  }

  protected stopShaking(): void {
    this.shaking.set(false);
  }
}
