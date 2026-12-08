import { DatePipe } from '@angular/common';
import { Component, OnInit, signal } from '@angular/core';
import {
  form,
  FormField,
  submit,
  TreeValidationResult,
  validateStandardSchema,
} from '@angular/forms/signals';
import { MatAnchor, MatButton } from '@angular/material/button';
import {
  MatError,
  MatFormField,
  MatHint,
  MatLabel,
  MatPrefix,
} from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import {
  InvitationAcceptanceFacade,
  InvitationLink,
  InvitationPreview,
  readInvitationLink,
} from '#kb-agent/auth/data-access/account';
import { AuthCardComponent } from '#kb-agent/auth/ui/card';
import { ACCOUNT_PATHS } from '#kb-agent/auth/feature/account/routing';
import {
  fieldErrors,
  hasErrorCode,
  SERVER_ERROR_KIND,
} from '#kb-agent/shared/data-access/http';
import { PreferencesFacade } from '#kb-agent/shared/data-access/preferences';
import {
  ACCEPT_INVITATION_FORM,
  AcceptInvitationForm,
} from './accept-invitation-form.schema';

const LINK_INVALID = 'invitations.link_invalid';

type AcceptanceState = 'loading' | 'ready' | 'joined' | 'invalid';

/**
 * The page the invitation email links to: shows the inviting workspace and the role, and joins it; an address without
 * an account chooses its password here. When the link is not valid, it says so.
 */
@Component({
  selector: 'kb-accept-invitation',
  imports: [
    AuthCardComponent,
    DatePipe,
    FormField,
    MatAnchor,
    MatButton,
    MatError,
    MatFormField,
    MatHint,
    MatIcon,
    MatInput,
    MatLabel,
    MatPrefix,
    RouterLink,
    TranslatePipe,
  ],
  templateUrl: './accept-invitation.component.html',
  styleUrl: './accept-invitation.component.scss',
})
export class AcceptInvitationComponent implements OnInit {
  protected readonly paths = ACCOUNT_PATHS;
  protected readonly serverError = SERVER_ERROR_KIND;
  protected readonly language = this._preferencesFacade.language;
  protected readonly state = signal<AcceptanceState>('loading');
  protected readonly invitation = signal<InvitationPreview | null>(null);
  protected readonly failures = signal(0);
  protected readonly joining = signal(false);
  protected readonly passwordForm;

  private readonly _model = signal<AcceptInvitationForm>({
    password: '',
    confirmPassword: '',
  });
  private _link: InvitationLink | null = null;

  constructor(
    private readonly _invitationAcceptanceFacade: InvitationAcceptanceFacade,
    private readonly _preferencesFacade: PreferencesFacade,
    private readonly _route: ActivatedRoute,
    private readonly _router: Router,
  ) {
    this.passwordForm = form(this._model, (path) =>
      validateStandardSchema(path, ACCEPT_INVITATION_FORM),
    );
  }

  public ngOnInit(): void {
    void this._inspect();
  }

  protected async join(): Promise<void> {
    this.joining.set(true);
    await this._accept(null);
    this.joining.set(false);
  }

  protected async createAccountAndJoin(event: Event): Promise<void> {
    event.preventDefault();
    await submit(this.passwordForm, () => this._accept(this._model().password));
  }

  private async _inspect(): Promise<void> {
    this._link = readInvitationLink(this._route.snapshot.fragment);
    await this._router.navigate([], {
      relativeTo: this._route,
      replaceUrl: true,
    });
    if (this._link === null) {
      this.state.set('invalid');
      return;
    }
    await this._invitationAcceptanceFacade.inspect(this._link).then(
      (invitation) => this._showInvitation(invitation),
      () => this.state.set('invalid'),
    );
  }

  private _showInvitation(invitation: InvitationPreview): void {
    this.invitation.set(invitation);
    this.state.set('ready');
  }

  private async _accept(
    password: string | null,
  ): Promise<TreeValidationResult> {
    if (this._link === null) {
      return undefined;
    }
    return this._invitationAcceptanceFacade.accept(this._link, password).then(
      () => this._showJoined(),
      (error: Error) => this._fail(error),
    );
  }

  private _showJoined(): undefined {
    this.state.set('joined');
    return undefined;
  }

  private _fail(error: Error): TreeValidationResult {
    if (hasErrorCode(error, LINK_INVALID)) {
      this.state.set('invalid');
      return undefined;
    }
    this.failures.update((failures) => failures + 1);
    return fieldErrors(error, this.passwordForm);
  }
}
