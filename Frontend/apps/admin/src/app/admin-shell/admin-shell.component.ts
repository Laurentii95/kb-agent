import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import {
  TenantSwitcherComponent,
  UserMenuComponent,
} from '#kb-agent/auth/feature/account';
import { ShellComponent } from '#kb-agent/shared/feature/shell';
import { ADMIN_MENU } from '../admin-menu';

@Component({
  imports: [
    RouterOutlet,
    ShellComponent,
    TenantSwitcherComponent,
    UserMenuComponent,
  ],
  selector: 'kb-admin-shell',
  styleUrl: './admin-shell.component.scss',
  templateUrl: './admin-shell.component.html',
})
export class AdminShellComponent {
  protected readonly menu = ADMIN_MENU;
}
