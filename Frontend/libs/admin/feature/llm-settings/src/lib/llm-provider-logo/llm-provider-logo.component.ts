import { Component, computed, input } from '@angular/core';
import { MatIcon, MatIconRegistry } from '@angular/material/icon';
import { DomSanitizer } from '@angular/platform-browser';
import { LlmProvider } from '#kb-agent/admin/data-access/llm-settings';

const LOGO_NAMESPACE = 'llm-provider';
const LOGO_FILES: Record<LlmProvider, string> = {
  Anthropic: 'provider-logos/claude-color.svg',
  OpenAI: 'provider-logos/openai.svg',
  Gemini: 'provider-logos/gemini-color.svg',
};

/**
 * The colored logo of an LLM provider, on a tonal tile.
 */
@Component({
  selector: 'kb-llm-provider-logo',
  imports: [MatIcon],
  templateUrl: './llm-provider-logo.component.html',
})
export class LlmProviderLogoComponent {
  /**
   * The provider whose logo is shown.
   */
  public readonly provider = input.required<LlmProvider>();

  protected readonly svgIcon = computed(
    () => `${LOGO_NAMESPACE}:${this._provider()}`,
  );

  private readonly _provider = this.provider;

  constructor(iconRegistry: MatIconRegistry, sanitizer: DomSanitizer) {
    for (const [provider, file] of Object.entries(LOGO_FILES)) {
      iconRegistry.addSvgIconInNamespace(
        LOGO_NAMESPACE,
        provider,
        sanitizer.bypassSecurityTrustResourceUrl(file),
      );
    }
  }
}
