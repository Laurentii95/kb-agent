import { CdkTextareaAutosize } from '@angular/cdk/text-field';
import { Component, signal } from '@angular/core';
import {
  form,
  FormField,
  submit,
  TreeValidationResult,
  validateStandardSchema,
} from '@angular/forms/signals';
import { MatIconButton } from '@angular/material/button';
import { ErrorStateMatcher } from '@angular/material/core';
import {
  MatError,
  MatFormField,
  MatLabel,
  MatPrefix,
  MatSuffix,
} from '@angular/material/form-field';
import { MatDialog } from '@angular/material/dialog';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { MatTooltip } from '@angular/material/tooltip';
import { Router } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import {
  ChatCostConfirmation,
  ChatFacade,
} from '#kb-agent/chat/data-access/chat';
import { conversationPath } from '#kb-agent/chat/feature/chat/routing';
import { fieldErrors } from '#kb-agent/shared/data-access/http';
import { CostConfirmationDialogComponent } from '../cost-confirmation-dialog/cost-confirmation-dialog.component';
import { ModelSelectComponent } from '../model-select/model-select.component';
import { QUESTION_FORM, QuestionForm } from './question-form.schema';

const SEND_KEY = 'Enter';

/**
 * The question to ask the assistant in the open conversation, or to start a new one with, and the model that answers
 * it; Enter sends it and
 * Shift+Enter starts a new line. A question whose cost the user must confirm asks again once confirmed. A question
 * that fails, or whose cost the user does not confirm, is given back to the user. Its errors show only once the user
 * tries to send it.
 */
@Component({
  selector: 'kb-question-form',
  imports: [
    CdkTextareaAutosize,
    FormField,
    MatError,
    MatFormField,
    MatIcon,
    MatIconButton,
    MatInput,
    MatLabel,
    MatPrefix,
    MatSuffix,
    MatTooltip,
    ModelSelectComponent,
    TranslatePipe,
  ],
  templateUrl: './question-form.component.html',
  styleUrl: './question-form.component.scss',
})
export class QuestionFormComponent {
  protected readonly questionForm;
  protected readonly pendingQuestion = this._chatFacade.pendingQuestion;
  protected readonly sendAttempted;
  protected readonly questionErrorState: ErrorStateMatcher = {
    isErrorState: () => false,
    isSignalErrorState: (field) =>
      field !== null && field().invalid() && this._sendAttempted(),
  };

  private readonly _sendAttempted = signal(false);
  private readonly _model = signal<QuestionForm>({ question: '' });
  private readonly _questionForm;

  constructor(
    private readonly _chatFacade: ChatFacade,
    private readonly _router: Router,
    private readonly _dialog: MatDialog,
  ) {
    this._questionForm = form(this._model, (path) =>
      validateStandardSchema(path, QUESTION_FORM),
    );
    this.questionForm = this._questionForm;
    this.sendAttempted = this._sendAttempted.asReadonly();
  }

  protected async ask(event: Event): Promise<void> {
    event.preventDefault();
    await this._submit();
  }

  protected async askOnEnter(event: KeyboardEvent): Promise<void> {
    if (event.key !== SEND_KEY || event.shiftKey || event.isComposing) {
      return;
    }
    event.preventDefault();
    await this._submit();
  }

  private async _submit(): Promise<void> {
    if (this._chatFacade.pendingQuestion() !== null) {
      return;
    }
    this._sendAttempted.set(true);
    await submit(this._questionForm, () => this._ask());
  }

  private async _ask(): Promise<TreeValidationResult> {
    const question = this._model().question.trim();
    this._clear();
    return this._askConfirmingTheCost(question, null).then(
      (conversationId) => this._show(question, conversationId),
      (error: Error) => this._giveBack(question, error),
    );
  }

  private async _askConfirmingTheCost(
    question: string,
    confirmedAgentRequestId: string | null,
  ): Promise<string | null> {
    const outcome = await this._chatFacade.ask(
      question,
      confirmedAgentRequestId,
    );
    if (outcome.kind === 'answered') {
      return outcome.conversationId;
    }
    const confirmed =
      confirmedAgentRequestId === null &&
      (await this._confirmCost(outcome.confirmation));
    return confirmed
      ? this._askConfirmingTheCost(
          question,
          outcome.confirmation.agentRequestId,
        )
      : null;
  }

  private async _confirmCost(
    confirmation: ChatCostConfirmation,
  ): Promise<boolean> {
    const confirmed: unknown = await firstValueFrom(
      this._dialog
        .open(CostConfirmationDialogComponent, { data: confirmation })
        .afterClosed(),
    );
    return confirmed === true;
  }

  private async _show(
    question: string,
    conversationId: string | null,
  ): Promise<undefined> {
    if (conversationId === null) {
      this._model.set({ question });
      return undefined;
    }
    if (this._chatFacade.conversationId() === conversationId) {
      await this._router.navigateByUrl(conversationPath(conversationId));
    }
    return undefined;
  }

  private _giveBack(question: string, error: Error): TreeValidationResult {
    this._model.set({ question });
    this._sendAttempted.set(true);
    return fieldErrors(error, this._questionForm);
  }

  private _clear(): void {
    this._model.set({ question: '' });
    this._questionForm().reset();
    this._sendAttempted.set(false);
  }
}
