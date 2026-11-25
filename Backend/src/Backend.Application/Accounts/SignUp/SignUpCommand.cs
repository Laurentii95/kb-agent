using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Accounts.SignUp;

/// <summary>Creates an account with its own tenant, owned by the new user, and asks to confirm the email address.</summary>
/// <param name="Email">The email address of the new account.</param>
/// <param name="Password">The password of the new account.</param>
/// <param name="WorkspaceName">The name of the user's own tenant.</param>
/// <param name="Language">The language of the user.</param>
public sealed record SignUpCommand(string Email, string Password, string WorkspaceName, Language Language)
    : IRequest<Result>, ITransactionalCommand
{
    public override string ToString() => nameof(SignUpCommand);
}
