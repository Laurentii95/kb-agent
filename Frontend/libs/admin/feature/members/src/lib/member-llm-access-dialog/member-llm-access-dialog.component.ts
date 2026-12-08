import { CurrencyPipe, DatePipe } from '@angular/common';
import {
  Component,
  computed,
  Inject,
  linkedSignal,
  OnInit,
  Signal,
  signal,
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
  MatHint,
  MatLabel,
  MatPrefix,
  MatSuffix,
} from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { MatProgressBar } from '@angular/material/progress-bar';
import { TranslatePipe } from '@ngx-translate/core';
import {
  LLM_MODEL_CATEGORIES,
  LLM_PROVIDERS,
  LlmModel,
  toUsageLimit,
  usageLimitText,
} from '#kb-agent/admin/data-access/llm-settings';
import {
  Member,
  MemberLlmAccess,
  MemberLlmAccessChange,
  MemberLlmAccessFacade,
} from '#kb-agent/admin/data-access/members';
import { fieldErrors } from '#kb-agent/shared/data-access/http';
import { PreferencesFacade } from '#kb-agent/shared/data-access/preferences';
import {
  MEMBER_LLM_ACCESS_FORM,
  MemberLlmAccessForm,
} from './member-llm-access-form.schema';

/**
 * The dialog that sets the models a member can use, by provider, category or single model, and their monthly usage
 * limit; it closes once the access is saved and shakes when the backend refuses it.
 */
@Component({
  selector: 'kb-member-llm-access-dialog',
  imports: [
    CurrencyPipe,
    DatePipe,
    FormField,
    MatButton,
    MatCheckbox,
    MatDialogActions,
    MatDialogClose,
    MatDialogContent,
    MatDialogTitle,
    MatError,
    MatFormField,
    MatHint,
    MatIcon,
    MatInput,
    MatLabel,
    MatPrefix,
    MatProgressBar,
    MatSuffix,
    TranslatePipe,
  ],
  templateUrl: './member-llm-access-dialog.component.html',
  styleUrl: './member-llm-access-dialog.component.scss',
})
export class MemberLlmAccessDialogComponent implements OnInit {
  protected readonly access: Signal<MemberLlmAccess | null>;
  protected readonly language = this._preferencesFacade.language;
  protected readonly shaking = signal(false);
  protected readonly formValue: Signal<MemberLlmAccessForm>;
  protected readonly modelsById: Signal<ReadonlyMap<string, LlmModel>>;
  protected readonly accessForm;

  private readonly _access = this._memberLlmAccessFacade.access;
  private readonly _model = linkedSignal<MemberLlmAccessForm>(() =>
    this._formOf(this._access()),
  );

  constructor(
    @Inject(MAT_DIALOG_DATA) protected readonly member: Member,
    private readonly _dialogRef: MatDialogRef<MemberLlmAccessDialogComponent>,
    private readonly _memberLlmAccessFacade: MemberLlmAccessFacade,
    private readonly _preferencesFacade: PreferencesFacade,
  ) {
    this.access = this._access;
    this.formValue = this._model.asReadonly();
    this.modelsById = computed(
      () =>
        new Map(
          (this._access()?.models ?? []).map((model) => [model.id, model]),
        ),
    );
    this.accessForm = form(this._model, (path) =>
      validateStandardSchema(path, MEMBER_LLM_ACCESS_FORM),
    );
  }

  public ngOnInit(): void {
    void this._memberLlmAccessFacade
      .load(this.member.id)
      .catch(() => undefined);
  }

  protected async save(event: Event): Promise<void> {
    event.preventDefault();
    await submit(this.accessForm, () => this._save());
  }

  protected stopShaking(): void {
    this.shaking.set(false);
  }

  private _formOf(access: MemberLlmAccess | null): MemberLlmAccessForm {
    const models = access?.models ?? [];
    return {
      allModels: access?.allModels ?? true,
      providers: LLM_PROVIDERS.filter((provider) =>
        models.some((model) => model.provider === provider),
      ).map((provider) => ({
        provider,
        selected: access?.providers.includes(provider) ?? false,
      })),
      categories: LLM_MODEL_CATEGORIES.filter((category) =>
        models.some((model) => model.category === category),
      ).map((category) => ({
        category,
        selected: access?.categories.includes(category) ?? false,
      })),
      models: models.map((model) => ({
        id: model.id,
        selected: access?.modelIds.includes(model.id) ?? false,
      })),
      monthlyLimitUsd: usageLimitText(access?.monthlyLimitUsd ?? null),
    };
  }

  private _changeOf(value: MemberLlmAccessForm): MemberLlmAccessChange {
    const shown = new Set(value.models.map((model) => model.id));
    const hidden = (this._access()?.modelIds ?? []).filter(
      (id) => !shown.has(id),
    );
    return {
      allModels: value.allModels,
      providers: value.providers
        .filter((entry) => entry.selected)
        .map((entry) => entry.provider),
      categories: value.categories
        .filter((entry) => entry.selected)
        .map((entry) => entry.category),
      modelIds: [
        ...value.models
          .filter((entry) => entry.selected)
          .map((entry) => entry.id),
        ...hidden,
      ],
      monthlyLimitUsd: toUsageLimit(value.monthlyLimitUsd),
    };
  }

  private async _save(): Promise<TreeValidationResult> {
    return this._memberLlmAccessFacade
      .save(this.member.id, this._changeOf(this._model()))
      .then(
        () => this._dialogRef.close(),
        (error: Error) => this._fail(error),
      );
  }

  private _fail(error: Error): TreeValidationResult {
    this.shaking.set(true);
    return fieldErrors(error, this.accessForm);
  }
}
