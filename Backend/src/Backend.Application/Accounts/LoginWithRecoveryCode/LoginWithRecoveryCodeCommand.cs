using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Accounts.LoginWithRecoveryCode;

/// <summary>Completes the two-factor step of a sign-in with one of the recovery codes, which is then used up.</summary>
/// <param name="RecoveryCode">One of the recovery codes shown when two-factor authentication was enabled.</param>
public sealed record LoginWithRecoveryCodeCommand(string RecoveryCode) : IRequest<Result>
{
    public override string ToString() => nameof(LoginWithRecoveryCodeCommand);
}
