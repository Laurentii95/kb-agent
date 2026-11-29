using Backend.Application.Common.Abstractions;
using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Accounts.RequestPasswordReset;

/// <summary>
/// Emails a password reset link when the address belongs to an account; the caller sees the same outcome in every
/// case, so the existence of an account is never revealed.
/// </summary>
public sealed class RequestPasswordResetHandler : IRequestHandler<RequestPasswordResetCommand, Result>
{
    private readonly IUserAccounts _accounts;

    private readonly IAppDbContext _dbContext;

    private readonly IJobQueue _jobQueue;

    private readonly AccountLinks _links;

    public RequestPasswordResetHandler(
        IUserAccounts accounts, IAppDbContext dbContext, IJobQueue jobQueue, AccountLinks links)
    {
        _accounts = accounts;
        _dbContext = dbContext;
        _jobQueue = jobQueue;
        _links = links;
    }

    public async Task<Result> Handle(RequestPasswordResetCommand request, CancellationToken cancellationToken)
    {
        if (await _accounts.FindByEmailAsync(request.Email) is not { } account)
        {
            return Result.Success();
        }

        var token = await _accounts.CreatePasswordResetTokenAsync(account.Id);
        _jobQueue.Enqueue(AccountEmails.PasswordReset(account.Email, account.Language, _links.PasswordReset(request.App, account.Id, token)));
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
