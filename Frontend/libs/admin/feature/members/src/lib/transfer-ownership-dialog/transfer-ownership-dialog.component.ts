import { Component, Inject, signal } from '@angular/core';
import {
  form,
  FormField,
  submit,
  validateStandardSchema,
} from '@angular/forms/signals';
import { MatButton } from '@angular/material/button';
import {
  MAT_DIALOG_DATA,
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
import { TranslatePipe } from '@ngx-translate/core';
import { Member, MembersFacade } from '#kb-agent/admin/data-access/members';
import {
  TRANSFER_OWNERSHIP_FORM,
  TransferOwnershipForm,
} from './transfer-ownership-form.schema';

/**
 * The dialog that makes a member the owner of the tenant, confirmed with the password of the user, who becomes an
 * administrator; it closes once the ownership is transferred and shakes when the backend refuses it.
 */
@Component({
  selector: 'kb-transfer-ownership-dialog',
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
    MatPrefix,
    TranslatePipe,
  ],
  templateUrl: './transfer-ownership-dialog.component.html',
  styleUrl: './transfer-ownership-dialog.component.scss',
})
export class TransferOwnershipDialogComponent {
  protected readonly shaking = signal(false);
  protected readonly transferForm;

  private readonly _model = signal<TransferOwnershipForm>({ password: '' });

  constructor(
    @Inject(MAT_DIALOG_DATA) protected readonly member: Member,
    private readonly _dialogRef: MatDialogRef<TransferOwnershipDialogComponent>,
    private readonly _membersFacade: MembersFacade,
  ) {
    this.transferForm = form(this._model, (path) =>
      validateStandardSchema(path, TRANSFER_OWNERSHIP_FORM),
    );
  }

  protected async transfer(event: Event): Promise<void> {
    event.preventDefault();
    await submit(this.transferForm, () => this._transfer());
  }

  protected stopShaking(): void {
    this.shaking.set(false);
  }

  private async _transfer(): Promise<undefined> {
    await this._membersFacade
      .transferOwnership(this.member, this._model().password)
      .then(
        () => this._dialogRef.close(),
        () => this.shaking.set(true),
      );
    return undefined;
  }
}
