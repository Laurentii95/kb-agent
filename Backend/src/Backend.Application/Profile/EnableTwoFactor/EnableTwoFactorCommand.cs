using Backend.Application.Common.Abstractions;
using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Profile.EnableTwoFactor;

/// <summary>Enables two-factor authentication of the signed-in caller with a code of the authenticator app just set up.</summary>
/// <param name="Code">The code shown by the authenticator app.</param>
public sealed record EnableTwoFactorCommand(string Code) : IRequest<Result<IReadOnlyList<string>>>, ITransactionalCommand
{
    public override string ToString() => nameof(EnableTwoFactorCommand);
}
