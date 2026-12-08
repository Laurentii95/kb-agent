import { Component, signal } from '@angular/core';
import {
  form,
  FormField,
  submit,
  validateStandardSchema,
} from '@angular/forms/signals';
import { MatButton } from '@angular/material/button';
import {
  MatDialogActions,
  MatDialogClose,
  MatDialogContent,
  MatDialogRef,
  MatDialogTitle,
} from '@angular/material/dialog';
import {
  MatError,
  MatFormField,
  MatLabel,
  MatPrefix,
} from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { MatOption, MatSelect } from '@angular/material/select';
import { TranslatePipe } from '@ngx-translate/core';
import { InvitationsFacade } from '#kb-agent/admin/data-access/invitations';
import { ROLE_LABELS } from '#kb-agent/admin/ui/roles';
import {
  INVITABLE_ROLES,
  INVITATION_FORM,
  InvitationForm,
} from './invitation-form.schema';

/**
 * The dialog that invites an address to join the tenant with a role; it closes once the invitation is sent and shakes
 * when the backend refuses it.
 */
@Component({
  selector: 'kb-invite-dialog',
  imports: [
    FormField,
    MatButton,
    MatDialogActions,
    MatDialogClose,
    MatDialogContent,
    MatDialogTitle,
    MatError,
    MatFormField,
    MatIcon,
    MatInput,
    MatLabel,
    MatOption,
    MatPrefix,
    MatSelect,
    TranslatePipe,
  ],
  templateUrl: './invite-dialog.component.html',
  styleUrl: './invite-dialog.component.scss',
})
export class InviteDialogComponent {
  protected readonly roles = INVITABLE_ROLES;
  protected readonly roleLabels = ROLE_LABELS;
  protected readonly shaking = signal(false);
  protected readonly invitationForm;

  private readonly _model = signal<InvitationForm>({
    email: '',
    role: 'Member',
  });

  constructor(
    private readonly _dialogRef: MatDialogRef<InviteDialogComponent>,
    private readonly _invitationsFacade: InvitationsFacade,
  ) {
    this.invitationForm = form(this._model, (path) =>
      validateStandardSchema(path, INVITATION_FORM),
    );
  }

  protected async send(event: Event): Promise<void> {
    event.preventDefault();
    await submit(this.invitationForm, () => this._send());
  }

  protected stopShaking(): void {
    this.shaking.set(false);
  }

  private async _send(): Promise<undefined> {
    const { email, role } = this._model();
    await this._invitationsFacade.invite({ email: email.trim(), role }).then(
      () => this._dialogRef.close(),
      () => this.shaking.set(true),
    );
    return undefined;
  }
}
