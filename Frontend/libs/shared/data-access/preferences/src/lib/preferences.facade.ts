import {
  computed,
  DOCUMENT,
  effect,
  Inject,
  Injectable,
  Signal,
  signal,
} from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import {
  FALLBACK_LANGUAGE,
  SUPPORTED_LANGUAGES,
  SupportedLanguage,
} from '#kb-agent/shared/util/i18n';
import { readPreferences, storePreferences } from './stored-preferences';
import { Theme } from './theme';

const DEFAULT_THEME: Theme = 'system';
const SYSTEM_COLOR_SCHEME = '';

/**
 * The display preferences of the user, theme and language, kept in the browser until they are saved in the profile.
 */
@Injectable({ providedIn: 'root' })
export class PreferencesFacade {
  /**
   * The chosen color theme.
   */
  public readonly theme: Signal<Theme>;

  /**
   * The current language of the UI.
   */
  public readonly language: Signal<SupportedLanguage>;

  private readonly _storage = this._document.defaultView?.localStorage;
  private readonly _theme = signal(
    readPreferences(this._storage).theme ?? DEFAULT_THEME,
  );

  constructor(
    private readonly _translateService: TranslateService,
    @Inject(DOCUMENT) private readonly _document: Document,
  ) {
    this.theme = this._theme.asReadonly();
    this.language = computed(() =>
      this._toSupportedLanguage(this._translateService.currentLang()),
    );
    effect(() => this._applyTheme(this._theme()));
  }

  /**
   * Switches the color theme and keeps the choice.
   *
   * @param theme The chosen theme.
   */
  public setTheme(theme: Theme): void {
    this._theme.set(theme);
    storePreferences(this._storage, { theme });
  }

  /**
   * Switches the language of the UI and keeps the choice.
   *
   * @param language The chosen language.
   * @returns Resolves when the translations of the language are loaded.
   */
  public async setLanguage(language: SupportedLanguage): Promise<void> {
    await firstValueFrom(this._translateService.use(language));
    storePreferences(this._storage, { language });
  }

  private _applyTheme(theme: Theme): void {
    this._document.documentElement.style.colorScheme =
      theme === DEFAULT_THEME ? SYSTEM_COLOR_SCHEME : theme;
  }

  private _toSupportedLanguage(language: string | null): SupportedLanguage {
    return (
      SUPPORTED_LANGUAGES.find((supported) => supported === language) ??
      FALLBACK_LANGUAGE
    );
  }
}
