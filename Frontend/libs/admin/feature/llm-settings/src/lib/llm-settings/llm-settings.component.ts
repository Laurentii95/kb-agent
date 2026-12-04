import { Component, OnInit, signal } from '@angular/core';
import { MatCard, MatCardContent } from '@angular/material/card';
import { MatDivider } from '@angular/material/divider';
import { TranslatePipe } from '@ngx-translate/core';
import { LlmSettingsFacade } from '#kb-agent/admin/data-access/llm-settings';
import { PageHeaderComponent } from '#kb-agent/shared/ui/page-header';
import { LlmDefaultModelComponent } from '../llm-default-model/llm-default-model.component';
import { LlmProviderKeysComponent } from '../llm-provider-keys/llm-provider-keys.component';

/**
 * The LLM settings of the tenant: the API keys of the providers and the default model. The card shakes when a change
 * fails.
 */
@Component({
  selector: 'kb-llm-settings',
  imports: [
    LlmDefaultModelComponent,
    LlmProviderKeysComponent,
    MatCard,
    MatCardContent,
    MatDivider,
    PageHeaderComponent,
    TranslatePipe,
  ],
  templateUrl: './llm-settings.component.html',
})
export class LlmSettingsComponent implements OnInit {
  protected readonly settings = this._llmSettingsFacade.settings;
  protected readonly shaking = signal(false);

  constructor(private readonly _llmSettingsFacade: LlmSettingsFacade) {}

  public async ngOnInit(): Promise<void> {
    await this._llmSettingsFacade.load();
  }

  protected shake(): void {
    this.shaking.set(true);
  }

  protected stopShaking(): void {
    this.shaking.set(false);
  }
}
