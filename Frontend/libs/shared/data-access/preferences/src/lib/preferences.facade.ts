import {
  computed,
  DOCUMENT,
  effect,
  Inject,
  Injectable,
  Optional,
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
import { PreferencesStore } from './preferences-store';
import { readPreferences, storePreferences } from './stored-preferences';
import { Theme } from './theme';

const DEFAULT_THEME: Theme = 'system';
const SYSTEM_COLOR_SCHEME = '';

/**
 * The display preferences of the user: theme and language, kept in the browser until they are saved in the profile,
 * and the state of the sidebar.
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

  /**
   * Whether the sidebar is collapsed to its icons.
   */
  public readonly sidebarCollapsed: Signal<boolean>;

  private readonly _storage = this._document.defaultView?.localStorage;
  private readonly _theme = signal(
    readPreferences(this._storage).theme ?? DEFAULT_THEME,
  );
  private _profileActive = false;
  private readonly _sidebarCollapsed = signal(
    readPreferences(this._storage).sidebarCollapsed ?? false,
  );

  constructor(
    private readonly _translateService: TranslateService,
    @Inject(DOCUMENT) private readonly _document: Document,
    @Optional() private readonly _preferencesStore: PreferencesStore | null,
  ) {
    this.theme = this._theme.asReadonly();
    this.sidebarCollapsed = this._sidebarCollapsed.asReadonly();
    this.language = computed(() => this._currentLanguage());
    effect(() => this._applyTheme(this._theme()));
  }

  /**
   * Switches the color theme and keeps the choice, also in the profile of the signed-in user.
   *
   * @param theme The chosen theme.
   * @returns Resolves when the choice is saved.
   */
  public async setTheme(theme: Theme): Promise<void> {
    this._useTheme(theme);
    await this._saveToProfile();
  }

  /**
   * Switches the language of the UI and keeps the choice, also in the profile of the signed-in user.
   *
   * @param language The chosen language.
   * @returns Resolves when the translations of the language are loaded and the choice is saved.
   */
  public async setLanguage(language: SupportedLanguage): Promise<void> {
    await this._useLanguage(language);
    await this._saveToProfile();
  }

  /**
   * Switches to the theme and the language saved in the profile of the user who signed in, and keeps them in the
   * browser too.
   *
   * @param theme The theme of the profile.
   * @param language The language of the profile.
   * @returns Resolves when the translations of the language are loaded.
   */
  public async applyProfile(
    theme: Theme,
    language: SupportedLanguage,
  ): Promise<void> {
    this._profileActive = true;
    this._useTheme(theme);
    await this._useLanguage(language);
  }

  /**
   * Stops saving the choices in a profile once nobody is signed in; the current theme and language stay.
   */
  public forgetProfile(): void {
    this._profileActive = false;
  }

  /**
   * Collapses the sidebar to its icons, or expands it, and keeps the choice.
   *
   * @param collapsed Whether the sidebar shows only its icons.
   */
  public setSidebarCollapsed(collapsed: boolean): void {
    this._sidebarCollapsed.set(collapsed);
    storePreferences(this._storage, { sidebarCollapsed: collapsed });
  }

  private async _saveToProfile(): Promise<void> {
    if (this._profileActive && this._preferencesStore !== null) {
      await this._preferencesStore.save({
        theme: this._theme(),
        language: this._currentLanguage(),
      });
    }
  }

  private _useTheme(theme: Theme): void {
    this._theme.set(theme);
    storePreferences(this._storage, { theme });
  }

  private async _useLanguage(language: SupportedLanguage): Promise<void> {
    await firstValueFrom(this._translateService.use(language));
    storePreferences(this._storage, { language });
  }

  private _applyTheme(theme: Theme): void {
    this._document.documentElement.style.colorScheme =
      theme === DEFAULT_THEME ? SYSTEM_COLOR_SCHEME : theme;
  }

  private _currentLanguage(): SupportedLanguage {
    const language = this._translateService.currentLang();
    return (
      SUPPORTED_LANGUAGES.find((supported) => supported === language) ??
      FALLBACK_LANGUAGE
    );
  }
}
