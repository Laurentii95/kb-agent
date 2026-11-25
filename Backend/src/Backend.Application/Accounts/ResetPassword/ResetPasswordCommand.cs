using Backend.Application.Common.Abstractions;
using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Accounts.ResetPassword;

/// <summary>Sets a new password with the values of the emailed reset link.</summary>
/// <param name="UserId">The account, from the reset link.</param>
/// <param name="Token">The token, from the reset link.</param>
/// <param name="NewPassword">The new password.</param>
public sealed record ResetPasswordCommand(Guid UserId, string Token, string NewPassword)
    : IRequest<Result>, ITransactionalCommand
{
    public override string ToString() => nameof(ResetPasswordCommand);
}
