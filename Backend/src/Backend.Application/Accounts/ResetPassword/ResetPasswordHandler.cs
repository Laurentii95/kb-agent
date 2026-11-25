using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Accounts.ResetPassword;

/// <summary>
/// Sets the new password and lifts any lockout, recording the reset in the audit trail of every tenant of the user;
/// the sessions of the user end at their next validation.
/// </summary>
public sealed class ResetPasswordHandler : IRequestHandler<ResetPasswordCommand, Result>
{
    private readonly IUserAccounts _accounts;

    private readonly AccountAudit _accountAudit;

    public ResetPasswordHandler(IUserAccounts accounts, AccountAudit accountAudit)
    {
        _accounts = accounts;
        _accountAudit = accountAudit;
    }

    public async Task<Result> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        if (!await _accounts.ResetPasswordAsync(request.UserId, request.Token, request.NewPassword))
        {
            return AccountErrors.ResetLinkInvalid;
        }

        await _accountAudit.RecordInEveryTenantAsync(
            request.UserId, AuditAction.PasswordReset, new PasswordResetMetadata(), cancellationToken);
        return Result.Success();
    }
}
