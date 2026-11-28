using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Profile.UpdateProfile;

/// <summary>Saves the preferences of the signed-in caller and issues the session again, so it carries the new language.</summary>
public sealed class UpdateProfileHandler : IRequestHandler<UpdateProfileCommand, Result>
{
    private readonly ICurrentUser _currentUser;

    private readonly IUserAccounts _accounts;

    private readonly ISessionCookie _sessionCookie;

    public UpdateProfileHandler(ICurrentUser currentUser, IUserAccounts accounts, ISessionCookie sessionCookie)
    {
        _currentUser = currentUser;
        _accounts = accounts;
        _sessionCookie = sessionCookie;
    }

    public async Task<Result> Handle(UpdateProfileCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not { } userId || await _accounts.FindByIdAsync(userId) is null)
        {
            return AccountErrors.SessionInvalid;
        }

        await _accounts.ChangePreferencesAsync(userId, request.Language, request.Theme);
        await _sessionCookie.RefreshAsync();
        return Result.Success();
    }
}
