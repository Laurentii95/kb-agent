import { BreakpointObserver, Breakpoints } from '@angular/cdk/layout';
import { Component, computed, input, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatIconButton } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIcon } from '@angular/material/icon';
import {
  MatListItem,
  MatListItemIcon,
  MatListItemTitle,
  MatNavList,
} from '@angular/material/list';
import { MatProgressBar } from '@angular/material/progress-bar';
import {
  MatSidenav,
  MatSidenavContainer,
  MatSidenavContent,
} from '@angular/material/sidenav';
import { MatToolbar } from '@angular/material/toolbar';
import { MatTooltip } from '@angular/material/tooltip';
import {
  NavigationCancel,
  NavigationEnd,
  NavigationError,
  NavigationStart,
  Router,
  RouterLink,
  RouterLinkActive,
} from '@angular/router';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { filter, map } from 'rxjs';
import { HttpActivityFacade } from '#kb-agent/shared/data-access/http';
import { PreferencesFacade } from '#kb-agent/shared/data-access/preferences';
import { AppVersionComponent } from '#kb-agent/shared/feature/version';
import { BadgeComponent } from '#kb-agent/shared/ui/badge';
import { CommandPaletteComponent } from '../command-palette/command-palette.component';
import { LanguageSelectorComponent } from '../language-selector/language-selector.component';
import { MenuItem } from '../menu-item';
import { PaginatorTextsService } from '../paginator-texts.service';
import { ThemeSelectorComponent } from '../theme-selector/theme-selector.component';

const COMMAND_PALETTE_LABEL_KEY = 'shared.shell.commandPalette.title';
const COMMAND_PALETTE_WIDTH = '560px';
const COMMAND_PALETTE_TOP = '15vh';

/**
 * The layout of the signed-in pages: a top bar, a sidebar built from the menu, which collapses to its icons on
 * desktop, and the content area. Content marked with the `kbShellTenantSwitcher` attribute is shown in the top bar after
 * the name of the application, and content marked with the `kbShellUserMenu` attribute at the end of the top bar; the command palette opens with `Ctrl+K` or `Cmd+K`. The paginators of its pages show their texts in the current
 * language.
 */
@Component({
  imports: [
    AppVersionComponent,
    BadgeComponent,
    LanguageSelectorComponent,
    MatIcon,
    MatIconButton,
    MatListItem,
    MatListItemIcon,
    MatListItemTitle,
    MatNavList,
    MatProgressBar,
    MatSidenav,
    MatSidenavContainer,
    MatSidenavContent,
    MatToolbar,
    MatTooltip,
    RouterLink,
    RouterLinkActive,
    ThemeSelectorComponent,
    TranslatePipe,
  ],
  selector: 'kb-shell',
  styleUrl: './shell.component.scss',
  templateUrl: './shell.component.html',
  host: {
    '(document:keydown.control.k)': 'openCommandPalette($event)',
    '(document:keydown.meta.k)': 'openCommandPalette($event)',
  },
})
export class ShellComponent {
  /**
   * The entries of the sidebar.
   */
  public readonly menu = input.required<readonly MenuItem[]>();

  /**
   * The translation key of the name of the application, shown in the top bar next to the product name; `null` shows
   * the product name alone.
   */
  public readonly appTitle = input<string | null>(null);

  protected readonly handset;
  protected readonly collapsed;
  protected readonly sidenavOpened = signal(false);
  protected readonly busy;

  private readonly _handset;
  private readonly _collapsed = this._preferencesFacade.sidebarCollapsed;

  constructor(
    private readonly _preferencesFacade: PreferencesFacade,
    private readonly _httpActivityFacade: HttpActivityFacade,
    private readonly _breakpointObserver: BreakpointObserver,
    private readonly _router: Router,
    private readonly _dialog: MatDialog,
    private readonly _translateService: TranslateService,
    private readonly _paginatorTextsService: PaginatorTextsService,
  ) {
    this._paginatorTextsService.translate();
    this._handset = toSignal(
      this._breakpointObserver
        .observe(Breakpoints.Handset)
        .pipe(map((state) => state.matches)),
      { initialValue: false },
    );
    this.handset = this._handset;
    this.collapsed = this._collapsed;
    const navigating = toSignal(
      this._router.events.pipe(
        filter(
          (event) =>
            event instanceof NavigationStart ||
            event instanceof NavigationEnd ||
            event instanceof NavigationCancel ||
            event instanceof NavigationError,
        ),
        map((event) => event instanceof NavigationStart),
      ),
      { initialValue: false },
    );
    this.busy = computed(() => navigating() || this._httpActivityFacade.busy());
  }

  protected toggleSidebar(): void {
    if (this._handset()) {
      this.sidenavOpened.update((opened) => !opened);
      return;
    }
    this._preferencesFacade.setSidebarCollapsed(!this._collapsed());
  }

  protected closeOnHandset(): void {
    if (this._handset()) {
      this.sidenavOpened.set(false);
    }
  }

  protected openCommandPalette(event?: Event): void {
    event?.preventDefault();
    if (this._dialog.openDialogs.length > 0) {
      return;
    }
    this._dialog.open(CommandPaletteComponent, {
      data: this.menu,
      width: COMMAND_PALETTE_WIDTH,
      position: { top: COMMAND_PALETTE_TOP },
      ariaLabel: String(
        this._translateService.instant(COMMAND_PALETTE_LABEL_KEY),
      ),
    });
  }
}
