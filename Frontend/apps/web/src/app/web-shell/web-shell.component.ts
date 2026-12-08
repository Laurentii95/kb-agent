import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import {
  TenantSwitcherComponent,
  UserMenuComponent,
} from '#kb-agent/auth/feature/account';
import { ShellComponent } from '#kb-agent/shared/feature/shell';
import { WEB_MENU } from '../web-menu';

@Component({
  imports: [
    RouterOutlet,
    ShellComponent,
    TenantSwitcherComponent,
    UserMenuComponent,
  ],
  selector: 'kb-web-shell',
  styleUrl: './web-shell.component.scss',
  templateUrl: './web-shell.component.html',
})
export class WebShellComponent {
  protected readonly menu = WEB_MENU;
}
