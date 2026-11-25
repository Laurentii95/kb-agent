using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Accounts.ConfirmEmail;

/// <summary>Confirms the email address of an account, so its owner can sign in.</summary>
public sealed class ConfirmEmailHandler : IRequestHandler<ConfirmEmailCommand, Result>
{
    private readonly IUserAccounts _accounts;

    public ConfirmEmailHandler(IUserAccounts accounts)
    {
        _accounts = accounts;
    }

    public async Task<Result> Handle(ConfirmEmailCommand request, CancellationToken cancellationToken) =>
        await _accounts.ConfirmEmailAsync(request.UserId, request.Token)
            ? Result.Success()
            : AccountErrors.ConfirmationLinkInvalid;
}
