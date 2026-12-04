import { Component, input, output, signal } from '@angular/core';
import {
  form,
  FormField,
  submit,
  TreeValidationResult,
  validateStandardSchema,
} from '@angular/forms/signals';
import { MatButton } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import {
  MatError,
  MatFormField,
  MatLabel,
  MatPrefix,
} from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { TranslatePipe } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import {
  LlmProviderKey,
  LlmSettingsFacade,
} from '#kb-agent/admin/data-access/llm-settings';
import { RemoveProviderKeyDialogComponent } from '../remove-provider-key-dialog/remove-provider-key-dialog.component';
import { fieldErrors } from '#kb-agent/shared/data-access/http';
import { API_KEY_FORM, ApiKeyForm } from './api-key-form.schema';

/**
 * The changes of the API key of a provider: a new key, verified by the provider when it is saved, or the removal of
 * the current one after a confirmation.
 */
@Component({
  selector: 'kb-llm-provider-key-form',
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
  templateUrl: './llm-provider-key-form.component.html',
})
export class LlmProviderKeyFormComponent {
  /**
   * The provider whose key is changed, with the state of its key.
   */
  public readonly providerKey = input.required<LlmProviderKey>();

  /**
   * Emits when a change of the key fails.
   */
  public readonly failed = output();

  protected readonly keyForm;
  protected readonly removing = signal(false);

  private readonly _providerKey = this.providerKey;
  private readonly _model = signal<ApiKeyForm>({ apiKey: '' });
  private readonly _keyForm;

  constructor(
    private readonly _llmSettingsFacade: LlmSettingsFacade,
    private readonly _dialog: MatDialog,
  ) {
    this._keyForm = form(this._model, (path) =>
      validateStandardSchema(path, API_KEY_FORM),
    );
    this.keyForm = this._keyForm;
  }

  protected async save(event: Event): Promise<void> {
    event.preventDefault();
    await submit(this._keyForm, () => this._save());
  }

  protected async remove(): Promise<void> {
    const provider = this._providerKey().provider;
    const confirmed: unknown = await firstValueFrom(
      this._dialog
        .open(RemoveProviderKeyDialogComponent, { data: provider })
        .afterClosed(),
    );
    if (confirmed !== true) {
      return;
    }
    this.removing.set(true);
    await this._llmSettingsFacade
      .removeProviderKey(provider)
      .catch(() => this.failed.emit())
      .finally(() => this.removing.set(false));
  }

  private async _save(): Promise<TreeValidationResult> {
    return this._llmSettingsFacade
      .setProviderKey(this._providerKey().provider, this._model().apiKey.trim())
      .then(
        () => this._clear(),
        (error: Error) => this._fail(error),
      );
  }

  private _clear(): undefined {
    this._model.set({ apiKey: '' });
    this._keyForm().reset();
    return undefined;
  }

  private _fail(error: Error): TreeValidationResult {
    this.failed.emit();
    return fieldErrors(error, this._keyForm);
  }
}
