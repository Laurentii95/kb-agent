using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Accounts.Login;

/// <summary>Signs a user in, in their oldest tenant, with the authentication cookie.</summary>
/// <param name="Email">The email address of the account.</param>
/// <param name="Password">The password of the account.</param>
public sealed record LoginCommand(string Email, string Password) : IRequest<Result>
{
    public override string ToString() => nameof(LoginCommand);
}
