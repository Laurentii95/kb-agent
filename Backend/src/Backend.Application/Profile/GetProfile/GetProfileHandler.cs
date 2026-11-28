using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Profile.GetProfile;

/// <summary>Returns the profile of the signed-in caller, with the number of recovery codes left.</summary>
public sealed class GetProfileHandler : IRequestHandler<GetProfileQuery, Result<ProfileDto>>
{
    private readonly ICurrentUser _currentUser;

    private readonly IUserAccounts _accounts;

    private readonly ITwoFactorAccounts _twoFactorAccounts;

    public GetProfileHandler(ICurrentUser currentUser, IUserAccounts accounts, ITwoFactorAccounts twoFactorAccounts)
    {
        _currentUser = currentUser;
        _accounts = accounts;
        _twoFactorAccounts = twoFactorAccounts;
    }

    public async Task<Result<ProfileDto>> Handle(GetProfileQuery request, CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not { } userId || await _accounts.FindByIdAsync(userId) is not { } account)
        {
            return AccountErrors.SessionInvalid;
        }

        var recoveryCodesLeft = account.TwoFactorEnabled ? await _twoFactorAccounts.CountRecoveryCodesAsync(userId) : 0;
        return new ProfileDto(account.Email, account.Language, account.Theme, account.TwoFactorEnabled, recoveryCodesLeft);
    }
}
