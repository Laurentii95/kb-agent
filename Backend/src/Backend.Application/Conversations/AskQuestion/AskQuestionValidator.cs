using FluentValidation;

namespace Backend.Application.Conversations.AskQuestion;

/// <summary>Validates the question asked to the agent.</summary>
public sealed class AskQuestionValidator : AbstractValidator<AskQuestionCommand>
{
    public AskQuestionValidator()
    {
        RuleFor(command => command.Question).ValidQuestion();
    }
}
