import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, input, linkedSignal, output } from '@angular/core';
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
  MatHint,
  MatLabel,
  MatPrefix,
  MatSuffix,
} from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { TranslatePipe } from '@ngx-translate/core';
import {
  UsageLimit,
  UsageLimitFacade,
} from '#kb-agent/admin/data-access/llm-settings';
import { fieldErrors } from '#kb-agent/shared/data-access/http';
import { PreferencesFacade } from '#kb-agent/shared/data-access/preferences';
import {
  toUsageLimit,
  USAGE_LIMIT_FORM,
  UsageLimitForm,
} from './usage-limit-form.schema';

/**
 * The section of the LLM settings with the estimated cost the tenant spent in the current month and its monthly limit,
 * beyond which the agent refuses the requests.
 */
@Component({
  selector: 'kb-usage-limit',
  imports: [
    CurrencyPipe,
    DatePipe,
    FormField,
    MatButton,
    MatError,
    MatFormField,
    MatHint,
    MatIcon,
    MatInput,
    MatLabel,
    MatPrefix,
    MatSuffix,
    TranslatePipe,
  ],
  templateUrl: './usage-limit.component.html',
})
export class UsageLimitComponent {
  /**
   * The usage limit of the tenant, with the cost spent in the current month.
   */
  public readonly usageLimit = input.required<UsageLimit>();

  /**
   * Emits when saving the limit fails.
   */
  public readonly failed = output();

  protected readonly language = this._preferencesFacade.language;
  protected readonly limitForm;

  private readonly _usageLimit = this.usageLimit;
  private readonly _model = linkedSignal<UsageLimitForm>(() => ({
    monthlyLimitUsd: this._formValueOf(this._usageLimit().monthlyLimitUsd),
  }));

  constructor(
    private readonly _usageLimitFacade: UsageLimitFacade,
    private readonly _preferencesFacade: PreferencesFacade,
  ) {
    this.limitForm = form(this._model, (path) =>
      validateStandardSchema(path, USAGE_LIMIT_FORM),
    );
  }

  protected async save(event: Event): Promise<void> {
    event.preventDefault();
    await submit(this.limitForm, () => this._save());
  }

  private _formValueOf(limit: number | null): string {
    return limit === null ? '' : String(limit);
  }

  private async _save(): Promise<TreeValidationResult> {
    return this._usageLimitFacade
      .save(toUsageLimit(this._model().monthlyLimitUsd))
      .then(
        () => undefined,
        (error: Error) => this._fail(error),
      );
  }

  private _fail(error: Error): TreeValidationResult {
    this.failed.emit();
    return fieldErrors(error, this.limitForm);
  }
}
