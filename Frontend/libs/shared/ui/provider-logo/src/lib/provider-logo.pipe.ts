import { Pipe, PipeTransform } from '@angular/core';
import { MatIconRegistry } from '@angular/material/icon';
import { DomSanitizer } from '@angular/platform-browser';

const LOGO_NAMESPACE = 'llm-provider';
const LOGO_FILES = {
  Anthropic: 'provider-logos/claude-color.svg',
  OpenAI: 'provider-logos/openai.svg',
  Gemini: 'provider-logos/gemini-color.svg',
} as const;

/**
 * An LLM provider that has a logo.
 */
export type LogoProvider = keyof typeof LOGO_FILES;

/**
 * The name of the `svgIcon` that shows the logo of an LLM provider, served by the app under `provider-logos/`.
 */
@Pipe({
  name: 'providerLogo',
})
export class ProviderLogoPipe implements PipeTransform {
  constructor(iconRegistry: MatIconRegistry, sanitizer: DomSanitizer) {
    for (const [provider, file] of Object.entries(LOGO_FILES)) {
      iconRegistry.addSvgIconInNamespace(
        LOGO_NAMESPACE,
        provider,
        sanitizer.bypassSecurityTrustResourceUrl(file),
      );
    }
  }

  /**
   * Gives the icon name of a provider's logo.
   *
   * @param provider The provider whose logo is shown.
   * @returns The name to pass to `svgIcon` of `mat-icon`.
   */
  public transform(provider: LogoProvider): string {
    return `${LOGO_NAMESPACE}:${provider}`;
  }
}
