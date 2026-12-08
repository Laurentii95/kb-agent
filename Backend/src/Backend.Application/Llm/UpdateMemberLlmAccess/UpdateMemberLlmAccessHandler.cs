using Backend.Application.Common.Abstractions;
using Backend.Application.Members;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using Backend.Domain.Llm;
using Backend.Domain.Tenants;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Llm.UpdateMemberLlmAccess;

/// <summary>
/// Changes the models a member of the active tenant can use and their monthly usage limit, recording each change; only
/// owners and administrators change them, never for the owner or for themselves.
/// </summary>
public sealed class UpdateMemberLlmAccessHandler : IRequestHandler<UpdateMemberLlmAccessCommand, Result>
{
    private readonly ICurrentUser _currentUser;

    private readonly IAppDbContext _dbContext;

    private readonly IAuditLog _auditLog;

    public UpdateMemberLlmAccessHandler(ICurrentUser currentUser, IAppDbContext dbContext, IAuditLog auditLog)
    {
        _currentUser = currentUser;
        _dbContext = dbContext;
        _auditLog = auditLog;
    }

    public async Task<Result> Handle(UpdateMemberLlmAccessCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser is not { UserId: { } userId, TenantId: { } tenantId, TenantRole: { } role })
        {
            return AccountErrors.SessionInvalid;
        }

        if (!MemberRules.ManagesMembers(role))
        {
            return MembershipErrors.ManageForbidden;
        }

        var membership = await _dbContext.Memberships
            .SingleOrDefaultAsync(membership => membership.Id == request.MembershipId, cancellationToken);
        if (membership is null)
        {
            return MembershipErrors.NotFound;
        }

        if (MemberRules.FindManageError(userId, membership) is { } error)
        {
            return error;
        }

        var access = await _dbContext.MemberLlmAccesses
            .SingleOrDefaultAsync(access => access.MembershipId == membership.Id, cancellationToken)
            ?? Add(MemberLlmAccess.Create(tenantId, membership.Id));
        ChangeModels(access, membership, request);
        ChangeUsageLimit(access, membership, request.MonthlyLimitUsd);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private MemberLlmAccess Add(MemberLlmAccess access)
    {
        _dbContext.MemberLlmAccesses.Add(access);
        return access;
    }

    private void ChangeModels(MemberLlmAccess access, Membership membership, UpdateMemberLlmAccessCommand request)
    {
        if (access.HasModels(request.AllModels, request.Providers, request.Categories, request.ModelIds))
        {
            return;
        }

        access.ChangeModels(request.AllModels, request.Providers, request.Categories, request.ModelIds);
        _auditLog.Record(AuditAction.MemberLlmAccessChanged, membership.Id, new MemberLlmAccessChangedMetadata(membership.UserId));
    }

    private void ChangeUsageLimit(MemberLlmAccess access, Membership membership, decimal? limitUsd)
    {
        if (access.MonthlyUsageLimitUsd == limitUsd)
        {
            return;
        }

        _auditLog.Record(
            AuditAction.MemberUsageLimitChanged,
            membership.Id,
            new MemberUsageLimitChangedMetadata(membership.UserId, access.MonthlyUsageLimitUsd, limitUsd));
        access.ChangeUsageLimit(limitUsd);
    }
}
