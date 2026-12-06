import {
  Component,
  computed,
  input,
  linkedSignal,
  output,
} from '@angular/core';
import {
  form,
  FormField,
  submit,
  TreeValidationResult,
  validateStandardSchema,
} from '@angular/forms/signals';
import { MatButton } from '@angular/material/button';
import { MatCheckbox } from '@angular/material/checkbox';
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
  LLM_MODEL_CATEGORIES,
  LlmModel,
  LlmModelCategory,
  LlmSettings,
  LlmSettingsFacade,
} from '#kb-agent/admin/data-access/llm-settings';
import { fieldErrors } from '#kb-agent/shared/data-access/http';
import { LlmProviderLogoComponent } from '../llm-provider-logo/llm-provider-logo.component';
import {
  LLM_MODELS_FORM,
  LlmModelsForm,
  NO_MODEL,
} from './llm-models-form.schema';

interface ModelEntry {
  model: LlmModel;
  index: number;
}

interface CategoryGroup {
  category: LlmModelCategory;
  entries: ModelEntry[];
}

/**
 * The section of the LLM settings with the models the tenant enables, grouped by category, and its default model,
 * chosen among them; both are saved together.
 */
@Component({
  selector: 'kb-llm-models',
  imports: [
    FormField,
    LlmProviderLogoComponent,
    MatButton,
    MatCheckbox,
    MatError,
    MatFormField,
    MatIcon,
    MatLabel,
    MatOption,
    MatPrefix,
    MatSelect,
    TranslatePipe,
  ],
  templateUrl: './llm-models.component.html',
})
export class LlmModelsComponent {
  /**
   * The settings of the tenant.
   */
  public readonly settings = input.required<LlmSettings>();

  /**
   * Emits when saving the models fails.
   */
  public readonly failed = output();

  protected readonly noModel = NO_MODEL;
  protected readonly modelsForm;
  protected readonly groups = computed(() => this._groups());
  protected readonly enabledModels = computed(() =>
    this._settings().models.filter(
      (_, index) => this._model().models[index]?.enabled,
    ),
  );

  private readonly _settings = this.settings;
  private readonly _model = linkedSignal<LlmModelsForm>(() =>
    this._formOf(this._settings()),
  );

  constructor(private readonly _llmSettingsFacade: LlmSettingsFacade) {
    this.modelsForm = form(this._model, (path) =>
      validateStandardSchema(path, LLM_MODELS_FORM),
    );
  }

  protected async save(event: Event): Promise<void> {
    event.preventDefault();
    await submit(this.modelsForm, () => this._save());
  }

  private _formOf(settings: LlmSettings): LlmModelsForm {
    return {
      models: settings.models.map((model) => ({
        id: model.id,
        enabled: settings.enabledModelIds.includes(model.id),
      })),
      defaultModelId: settings.defaultModelId ?? NO_MODEL,
    };
  }

  private _groups(): CategoryGroup[] {
    const entries = this._settings().models.map((model, index) => ({
      model,
      index,
    }));
    return LLM_MODEL_CATEGORIES.map((category) => ({
      category,
      entries: entries.filter((entry) => entry.model.category === category),
    })).filter((group) => group.entries.length > 0);
  }

  private async _save(): Promise<TreeValidationResult> {
    const { models, defaultModelId } = this._model();
    const enabledModelIds = models
      .filter((model) => model.enabled)
      .map((model) => model.id);
    return this._llmSettingsFacade
      .saveModels(
        enabledModelIds,
        defaultModelId === NO_MODEL ? null : defaultModelId,
      )
      .then(
        () => undefined,
        (error: Error) => this._fail(error),
      );
  }

  private _fail(error: Error): TreeValidationResult {
    this.failed.emit();
    return fieldErrors(error, this.modelsForm);
  }
}
