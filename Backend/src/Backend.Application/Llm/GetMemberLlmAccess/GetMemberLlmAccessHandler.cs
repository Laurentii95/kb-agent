using Backend.Application.Common.Abstractions;
using Backend.Application.Llm.GetLlmSettings;
using Backend.Application.Members;
using Backend.Domain.Accounts;
using Backend.Domain.Common;
using Backend.Domain.Tenants;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Backend.Application.Llm.GetMemberLlmAccess;

/// <summary>
/// Returns the models a member of the active tenant can use, their monthly usage limit and what they spent in the
/// current month, to the owners and administrators who manage that member.
/// </summary>
public sealed class GetMemberLlmAccessHandler : IRequestHandler<GetMemberLlmAccessQuery, Result<MemberLlmAccessDto>>
{
    private readonly ICurrentUser _currentUser;

    private readonly IAppDbContext _dbContext;

    private readonly TimeProvider _timeProvider;

    private readonly LlmModelCatalogOptions _catalog;

    public GetMemberLlmAccessHandler(
        ICurrentUser currentUser, IAppDbContext dbContext, TimeProvider timeProvider, IOptions<LlmModelCatalogOptions> catalog)
    {
        _currentUser = currentUser;
        _dbContext = dbContext;
        _timeProvider = timeProvider;
        _catalog = catalog.Value;
    }

    public async Task<Result<MemberLlmAccessDto>> Handle(GetMemberLlmAccessQuery request, CancellationToken cancellationToken)
    {
        if (_currentUser is not { UserId: { } userId, TenantId: not null, TenantRole: { } role })
        {
            return AccountErrors.SessionInvalid;
        }

        if (!MemberRules.ManagesMembers(role))
        {
            return MembershipErrors.ManageForbidden;
        }

        var membership = await _dbContext.Memberships.AsNoTracking()
            .SingleOrDefaultAsync(membership => membership.Id == request.MembershipId, cancellationToken);
        if (membership is null)
        {
            return MembershipErrors.NotFound;
        }

        if (MemberRules.FindManageError(userId, membership) is { } error)
        {
            return error;
        }

        var access = await _dbContext.MemberLlmAccesses.AsNoTracking()
            .SingleOrDefaultAsync(access => access.MembershipId == membership.Id, cancellationToken);
        var month = TenantMonthlyUsage.MonthOf(_timeProvider.GetUtcNow());
        var spent = await _dbContext.MemberMonthlyUsages
            .Where(usage => usage.MembershipId == membership.Id && usage.Month == month)
            .Select(usage => usage.CostUsd)
            .SingleOrDefaultAsync(cancellationToken);
        var models = await _dbContext.UsableLlmModelsAsync(_catalog.Models, cancellationToken);
        return new MemberLlmAccessDto(
            membership.Id,
            access?.AllModels ?? true,
            access?.Providers ?? [],
            access?.Categories ?? [],
            access?.ModelIds ?? [],
            access?.MonthlyUsageLimitUsd,
            month,
            spent,
            models.Usable.Select(model => new LlmModelDto(model.Id, model.Provider, model.DisplayName, model.Category)).ToList());
    }
}
