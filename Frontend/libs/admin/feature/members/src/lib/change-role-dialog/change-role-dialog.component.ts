import { Component, Inject, signal, WritableSignal } from '@angular/core';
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
  MatFormField,
  MatLabel,
  MatPrefix,
} from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatOption, MatSelect } from '@angular/material/select';
import { TranslatePipe } from '@ngx-translate/core';
import { Member, MembersFacade } from '#kb-agent/admin/data-access/members';
import { ROLE_LABELS } from '#kb-agent/admin/ui/roles';
import {
  ASSIGNABLE_ROLES,
  CHANGE_ROLE_FORM,
  ChangeRoleForm,
} from './change-role-form.schema';

/**
 * The dialog that changes the role of a member between administrator and member; it closes once the role is saved
 * and shakes when the backend refuses it.
 */
@Component({
  selector: 'kb-change-role-dialog',
  imports: [
    FormField,
    MatButton,
    MatDialogActions,
    MatDialogClose,
    MatDialogContent,
    MatDialogTitle,
    MatFormField,
    MatIcon,
    MatLabel,
    MatOption,
    MatPrefix,
    MatSelect,
    TranslatePipe,
  ],
  templateUrl: './change-role-dialog.component.html',
  styleUrl: './change-role-dialog.component.scss',
})
export class ChangeRoleDialogComponent {
  protected readonly roles = ASSIGNABLE_ROLES;
  protected readonly roleLabels = ROLE_LABELS;
  protected readonly shaking = signal(false);
  protected readonly roleForm;

  private readonly _model: WritableSignal<ChangeRoleForm>;

  constructor(
    @Inject(MAT_DIALOG_DATA) protected readonly member: Member,
    private readonly _dialogRef: MatDialogRef<ChangeRoleDialogComponent>,
    private readonly _membersFacade: MembersFacade,
  ) {
    this._model = signal<ChangeRoleForm>({
      role: member.role === 'Admin' ? 'Admin' : 'Member',
    });
    this.roleForm = form(this._model, (path) =>
      validateStandardSchema(path, CHANGE_ROLE_FORM),
    );
  }

  protected async save(event: Event): Promise<void> {
    event.preventDefault();
    await submit(this.roleForm, () => this._save());
  }

  protected stopShaking(): void {
    this.shaking.set(false);
  }

  private async _save(): Promise<undefined> {
    await this._membersFacade.changeRole(this.member, this._model().role).then(
      () => this._dialogRef.close(),
      () => this.shaking.set(true),
    );
    return undefined;
  }
}
