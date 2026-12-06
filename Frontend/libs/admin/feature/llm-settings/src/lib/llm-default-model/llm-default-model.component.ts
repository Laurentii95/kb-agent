import { Component, effect, input, output, signal } from '@angular/core';
import {
  form,
  FormField,
  submit,
  TreeValidationResult,
} from '@angular/forms/signals';
import { MatButton } from '@angular/material/button';
import {
  MatError,
  MatFormField,
  MatLabel,
  MatPrefix,
} from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatOption, MatSelect } from '@angular/material/select';
import { TranslatePipe } from '@ngx-translate/core';
import {
  LlmSettings,
  LlmSettingsFacade,
} from '#kb-agent/admin/data-access/llm-settings';
import { fieldErrors } from '#kb-agent/shared/data-access/http';

const NO_MODEL = '';

interface DefaultModelForm extends Record<string, string> {
  defaultModelId: string;
}

/**
 * The section of the LLM settings with the default model of the tenant, chosen among the models of the providers
 * with a key.
 */
@Component({
  selector: 'kb-llm-default-model',
  imports: [
    FormField,
    MatButton,
    MatError,
    MatFormField,
    MatIcon,
    MatLabel,
    MatOption,
    MatPrefix,
    MatSelect,
    TranslatePipe,
  ],
  templateUrl: './llm-default-model.component.html',
})
export class LlmDefaultModelComponent {
  /**
   * The settings of the tenant.
   */
  public readonly settings = input.required<LlmSettings>();

  /**
   * Emits when saving the default model fails.
   */
  public readonly failed = output();

  protected readonly noModel = NO_MODEL;
  protected readonly modelForm;

  private readonly _settings = this.settings;
  private readonly _model = signal<DefaultModelForm>({
    defaultModelId: NO_MODEL,
  });

  constructor(private readonly _llmSettingsFacade: LlmSettingsFacade) {
    this.modelForm = form(this._model);
    effect(() =>
      this._model.set({
        defaultModelId: this._settings().defaultModelId ?? NO_MODEL,
      }),
    );
  }

  protected async save(event: Event): Promise<void> {
    event.preventDefault();
    await submit(this.modelForm, () => this._save());
  }

  private async _save(): Promise<TreeValidationResult> {
    const modelId = this._model().defaultModelId;
    const defaultModelId = modelId === NO_MODEL ? null : modelId;
    return this._llmSettingsFacade
      .saveModels(
        defaultModelId === null ? [] : [defaultModelId],
        defaultModelId,
      )
      .then(
        () => undefined,
        (error: Error) => this._fail(error),
      );
  }

  private _fail(error: Error): TreeValidationResult {
    this.failed.emit();
    return fieldErrors(error, this.modelForm);
  }
}
