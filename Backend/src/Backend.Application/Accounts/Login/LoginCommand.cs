using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Accounts.Login;

/// <summary>
/// Signs a user in, in their oldest tenant, with the authentication cookie; with two-factor authentication enabled, it
/// starts the two-factor step instead.
/// </summary>
/// <param name="Email">The email address of the account.</param>
/// <param name="Password">The password of the account.</param>
public sealed record LoginCommand(string Email, string Password) : IRequest<Result<LoginDto>>
{
    public override string ToString() => nameof(LoginCommand);
}
