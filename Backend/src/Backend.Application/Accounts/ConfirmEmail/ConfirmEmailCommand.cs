using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Accounts.ConfirmEmail;

/// <summary>Confirms the email address of an account with the token of the confirmation link.</summary>
/// <param name="UserId">The account, from the confirmation link.</param>
/// <param name="Token">The token, from the confirmation link.</param>
public sealed record ConfirmEmailCommand(Guid UserId, string Token) : IRequest<Result>
{
    public override string ToString() => nameof(ConfirmEmailCommand);
}
