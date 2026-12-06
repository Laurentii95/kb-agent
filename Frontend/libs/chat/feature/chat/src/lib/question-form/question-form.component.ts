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
import {
  MatError,
  MatFormField,
  MatLabel,
  MatPrefix,
  MatSuffix,
} from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { MatTooltip } from '@angular/material/tooltip';
import { Router } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { ChatFacade } from '#kb-agent/chat/data-access/chat';
import { conversationPath } from '#kb-agent/chat/feature/chat/routing';
import { fieldErrors } from '#kb-agent/shared/data-access/http';
import { QUESTION_FORM, QuestionForm } from './question-form.schema';

const SEND_KEY = 'Enter';

/**
 * The question to ask the assistant in the open conversation, or to start a new one with; Enter sends it and
 * Shift+Enter starts a new line. A question that fails is given back to the user.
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
    TranslatePipe,
  ],
  templateUrl: './question-form.component.html',
  styleUrl: './question-form.component.scss',
})
export class QuestionFormComponent {
  protected readonly questionForm;
  protected readonly pendingQuestion = this._chatFacade.pendingQuestion;

  private readonly _model = signal<QuestionForm>({ question: '' });
  private readonly _questionForm;

  constructor(
    private readonly _chatFacade: ChatFacade,
    private readonly _router: Router,
  ) {
    this._questionForm = form(this._model, (path) =>
      validateStandardSchema(path, QUESTION_FORM),
    );
    this.questionForm = this._questionForm;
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
    await submit(this._questionForm, () => this._ask());
  }

  private async _ask(): Promise<TreeValidationResult> {
    const question = this._model().question.trim();
    this._clear();
    return this._chatFacade.ask(question).then(
      (conversationId) => this._show(conversationId),
      (error: Error) => this._giveBack(question, error),
    );
  }

  private async _show(conversationId: string): Promise<undefined> {
    if (this._chatFacade.conversationId() === conversationId) {
      await this._router.navigateByUrl(conversationPath(conversationId));
    }
    return undefined;
  }

  private _giveBack(question: string, error: Error): TreeValidationResult {
    this._model.set({ question });
    return fieldErrors(error, this._questionForm);
  }

  private _clear(): void {
    this._model.set({ question: '' });
    this._questionForm().reset();
  }
}
