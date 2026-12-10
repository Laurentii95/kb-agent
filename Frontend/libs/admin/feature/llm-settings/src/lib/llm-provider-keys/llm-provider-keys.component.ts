import { DatePipe } from '@angular/common';
import { Component, input, output } from '@angular/core';
import { MatDivider } from '@angular/material/divider';
import { MatIcon } from '@angular/material/icon';
import { MatTooltip } from '@angular/material/tooltip';
import { TranslatePipe } from '@ngx-translate/core';
import { LlmSettings } from '#kb-agent/admin/data-access/llm-settings';
import { PreferencesFacade } from '#kb-agent/shared/data-access/preferences';
import { BadgeComponent } from '#kb-agent/shared/ui/badge';
import { ProviderLogoPipe } from '#kb-agent/shared/ui/provider-logo';
import { LlmProviderKeyFormComponent } from '../llm-provider-key-form/llm-provider-key-form.component';

/**
 * The section of the LLM settings with the providers and the state of their API keys; the owner of the tenant also
 * changes the keys there.
 */
@Component({
  selector: 'kb-llm-provider-keys',
  imports: [
    BadgeComponent,
    DatePipe,
    LlmProviderKeyFormComponent,
    MatDivider,
    MatIcon,
    MatTooltip,
    ProviderLogoPipe,
    TranslatePipe,
  ],
  templateUrl: './llm-provider-keys.component.html',
})
export class LlmProviderKeysComponent {
  /**
   * The settings of the tenant.
   */
  public readonly settings = input.required<LlmSettings>();

  /**
   * Emits when a change of a key fails.
   */
  public readonly failed = output();

  protected readonly language = this._preferencesFacade.language;

  constructor(private readonly _preferencesFacade: PreferencesFacade) {}
}
