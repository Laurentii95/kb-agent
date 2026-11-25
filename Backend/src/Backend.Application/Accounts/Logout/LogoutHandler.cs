using Backend.Application.Common.Abstractions;
using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Accounts.Logout;

/// <summary>Removes the authentication cookie of the caller; without a session it does nothing.</summary>
public sealed class LogoutHandler : IRequestHandler<LogoutCommand, Result>
{
    private readonly ISessionCookie _sessionCookie;

    public LogoutHandler(ISessionCookie sessionCookie)
    {
        _sessionCookie = sessionCookie;
    }

    public async Task<Result> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        await _sessionCookie.SignOutAsync();
        return Result.Success();
    }
}
