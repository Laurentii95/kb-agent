using Backend.Domain.Conversations;
using FluentValidation;

namespace Backend.Application.Conversations;

/// <summary>The validation rules of the questions to the agent, and their normalization.</summary>
public static class ConversationRules
{
    /// <summary>Requires a question that is not blank and stays within the maximum length once trimmed.</summary>
    /// <param name="rule">The rule of the question property.</param>
    /// <typeparam name="T">The validated command.</typeparam>
    /// <returns>The rule, for chaining.</returns>
    public static IRuleBuilderOptions<T, string> ValidQuestion<T>(this IRuleBuilder<T, string> rule) =>
        rule.Must(question => Trim(question) is { Length: > 0 and <= Conversation.QuestionMaxLength })
            .WithErrorCode(ConversationErrors.QuestionInvalidCode);

    /// <summary>Removes the leading and trailing white space of a question.</summary>
    /// <param name="question">The question entered by the caller.</param>
    /// <returns>The question as stored and sent to the agent.</returns>
    public static string NormalizeQuestion(string? question) => Trim(question);

    private static string Trim(string? question) => question?.Trim() ?? string.Empty;
}
