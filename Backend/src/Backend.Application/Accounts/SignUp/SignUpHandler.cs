using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using Backend.Domain.Tenants;
using MediatR;

namespace Backend.Application.Accounts.SignUp;

/// <summary>
/// Creates the account, its own tenant and the owner membership, and emails the confirmation link; an address that
/// already has an account gets an email instead, and the caller sees the same outcome.
/// </summary>
public sealed class SignUpHandler : IRequestHandler<SignUpCommand, Result>
{
    private readonly IUserAccounts _accounts;

    private readonly IAccountContext _accountContext;

    private readonly IAppDbContext _dbContext;

    private readonly IAuditLog _auditLog;

    private readonly IJobQueue _jobQueue;

    private readonly AccountLinks _links;

    private readonly TimeProvider _timeProvider;

    public SignUpHandler(
        IUserAccounts accounts,
        IAccountContext accountContext,
        IAppDbContext dbContext,
        IAuditLog auditLog,
        IJobQueue jobQueue,
        AccountLinks links,
        TimeProvider timeProvider)
    {
        _accounts = accounts;
        _accountContext = accountContext;
        _dbContext = dbContext;
        _auditLog = auditLog;
        _jobQueue = jobQueue;
        _links = links;
        _timeProvider = timeProvider;
    }

    public async Task<Result> Handle(SignUpCommand request, CancellationToken cancellationToken)
    {
        if (await _accounts.FindByEmailAsync(request.Email) is { } existing)
        {
            var resetToken = await _accounts.CreatePasswordResetTokenAsync(existing.Id);
            _jobQueue.Enqueue(AccountEmails.AccountAlreadyExists(
                existing.Email, existing.Language, _links.PasswordReset(ClientApp.Admin, existing.Id, resetToken)));
        }
        else
        {
            await CreateAccountAsync(request, cancellationToken);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private async Task CreateAccountAsync(SignUpCommand request, CancellationToken cancellationToken)
    {
        var user = await _accounts.CreateAsync(request.Email, request.Password, request.Language);
        var now = _timeProvider.GetUtcNow();
        var tenant = Tenant.Create(request.WorkspaceName.Trim(), now);
        var membership = Membership.Create(tenant.Id, user.Id, TenantRole.Owner, now);

        await _accountContext.ActAsAsync(user.Id, tenant.Id, TenantRole.Owner, cancellationToken);
        _dbContext.Tenants.Add(tenant);
        _dbContext.Memberships.Add(membership);
        _auditLog.Record(AuditAction.TenantCreated, tenant.Id, new TenantCreatedMetadata(user.Id));
        _auditLog.Record(AuditAction.MembershipCreated, membership.Id, new MembershipCreatedMetadata(user.Id, membership.Role));

        var confirmationToken = await _accounts.CreateEmailConfirmationTokenAsync(user.Id);
        _jobQueue.Enqueue(AccountEmails.EmailConfirmation(
            user.Email, user.Language, _links.EmailConfirmation(ClientApp.Admin, user.Id, confirmationToken)));
    }
}
