using Backend.Application.Common.Abstractions;
using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Accounts.ResendEmailConfirmation;

/// <summary>
/// Emails a new confirmation link when the address belongs to an unconfirmed account; the caller sees the same
/// outcome in every case, so the existence of an account is never revealed.
/// </summary>
public sealed class ResendEmailConfirmationHandler : IRequestHandler<ResendEmailConfirmationCommand, Result>
{
    private readonly IUserAccounts _accounts;

    private readonly IAppDbContext _dbContext;

    private readonly IJobQueue _jobQueue;

    private readonly AccountLinks _links;

    public ResendEmailConfirmationHandler(
        IUserAccounts accounts, IAppDbContext dbContext, IJobQueue jobQueue, AccountLinks links)
    {
        _accounts = accounts;
        _dbContext = dbContext;
        _jobQueue = jobQueue;
        _links = links;
    }

    public async Task<Result> Handle(ResendEmailConfirmationCommand request, CancellationToken cancellationToken)
    {
        if (await _accounts.FindByEmailAsync(request.Email) is not { EmailConfirmed: false } account)
        {
            return Result.Success();
        }

        var token = await _accounts.CreateEmailConfirmationTokenAsync(account.Id);
        _jobQueue.Enqueue(AccountEmails.EmailConfirmation(
            account.Email, account.Language, _links.EmailConfirmation(request.App, account.Id, token)));
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
