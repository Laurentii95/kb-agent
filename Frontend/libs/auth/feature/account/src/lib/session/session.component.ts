import { Component } from '@angular/core';
import { MatCard, MatCardContent } from '@angular/material/card';
import { TranslatePipe } from '@ngx-translate/core';
import { SessionFacade } from '#kb-agent/auth/data-access/account';
import { PageHeaderComponent } from '#kb-agent/shared/ui/page-header';

/**
 * The workspace of the signed-in user: its name, the user's role in it and their email address.
 */
@Component({
  selector: 'kb-session',
  imports: [MatCard, MatCardContent, PageHeaderComponent, TranslatePipe],
  templateUrl: './session.component.html',
  styleUrl: './session.component.scss',
})
export class SessionComponent {
  protected readonly session = this._sessionFacade.session;

  constructor(private readonly _sessionFacade: SessionFacade) {}
}
