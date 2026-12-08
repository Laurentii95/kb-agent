import { Component, output, signal } from '@angular/core';
import {
  form,
  FormField,
  submit,
  TreeValidationResult,
  validateStandardSchema,
} from '@angular/forms/signals';
import { MatButton } from '@angular/material/button';
import {
  MatError,
  MatFormField,
  MatLabel,
  MatPrefix,
} from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { TranslatePipe } from '@ngx-translate/core';
import { SessionFacade } from '#kb-agent/auth/data-access/account';
import {
  fieldErrors,
  SERVER_ERROR_KIND,
} from '#kb-agent/shared/data-access/http';
import {
  CREATE_TENANT_FORM,
  CreateTenantForm,
} from './create-tenant-form.schema';

/**
 * The form that creates a workspace owned by the user, which becomes the current workspace of the session.
 */
@Component({
  imports: [
    FormField,
    MatButton,
    MatError,
    MatFormField,
    MatIcon,
    MatInput,
    MatLabel,
    MatPrefix,
    TranslatePipe,
  ],
  selector: 'kb-create-tenant-form',
  styleUrl: './create-tenant-form.component.scss',
  templateUrl: './create-tenant-form.component.html',
})
export class CreateTenantFormComponent {
  /**
   * Emits once the workspace is created and the session works in it.
   */
  public readonly created = output();

  /**
   * Emits every time the creation is refused.
   */
  public readonly failed = output();

  protected readonly serverError = SERVER_ERROR_KIND;
  protected readonly tenantForm;

  private readonly _model = signal<CreateTenantForm>({ name: '' });

  constructor(private readonly _sessionFacade: SessionFacade) {
    this.tenantForm = form(this._model, (path) =>
      validateStandardSchema(path, CREATE_TENANT_FORM),
    );
  }

  protected async create(event: Event): Promise<void> {
    event.preventDefault();
    await submit(this.tenantForm, () => this._createTenant());
  }

  private async _createTenant(): Promise<TreeValidationResult> {
    return this._sessionFacade
      .createTenant({ name: this._model().name.trim() })
      .then(
        () => this._emitCreated(),
        (error: Error) => this._fail(error),
      );
  }

  private _emitCreated(): undefined {
    this.created.emit();
    return undefined;
  }

  private _fail(error: Error): TreeValidationResult {
    this.failed.emit();
    return fieldErrors(error, this.tenantForm);
  }
}
