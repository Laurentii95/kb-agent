using Backend.Application.Common.Abstractions;
using Backend.Application.Common.Paging;
using Backend.Domain.Accounts;
using Backend.Domain.Common;
using Backend.Domain.Tenants;
using MediatR;

namespace Backend.Application.Members.SearchMembers;

/// <summary>
/// Returns one page of the members of the active tenant, filtered by role and address and sorted, with what the caller
/// can do on each; only owners and administrators see them.
/// </summary>
public sealed class SearchMembersHandler : IRequestHandler<SearchMembersQuery, Result<PagedResult<MemberDto>>>
{
    private readonly ICurrentUser _currentUser;

    private readonly ITenantMembers _tenantMembers;

    public SearchMembersHandler(ICurrentUser currentUser, ITenantMembers tenantMembers)
    {
        _currentUser = currentUser;
        _tenantMembers = tenantMembers;
    }

    public async Task<Result<PagedResult<MemberDto>>> Handle(SearchMembersQuery request, CancellationToken cancellationToken)
    {
        if (_currentUser is not { UserId: { } userId, TenantId: not null, TenantRole: { } role })
        {
            return AccountErrors.SessionInvalid;
        }

        if (!MemberRules.ManagesMembers(role))
        {
            return MembershipErrors.ManageForbidden;
        }

        var query = FilterBySearch(FilterByRole(_tenantMembers.Members, request.Role), request.Search);
        var page = await Sort(query, request.Sort).ToPagedResultAsync(request.Page, cancellationToken);
        return new PagedResult<MemberDto>(
            page.Items.Select(member => MemberDto.From(member, userId, role)).ToList(),
            page.TotalCount,
            page.Offset,
            page.Limit);
    }

    private static IQueryable<TenantMember> FilterByRole(IQueryable<TenantMember> query, IReadOnlyList<TenantRole>? roles) =>
        roles is { Count: > 0 } ? query.Where(member => roles.Contains(member.Role)) : query;

    private static IQueryable<TenantMember> FilterBySearch(IQueryable<TenantMember> query, string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
        {
            return query;
        }

        var text = search.Trim().ToLowerInvariant();
        return query.Where(member => member.Email.ToLower().Contains(text));
    }

    private static IQueryable<TenantMember> Sort(IQueryable<TenantMember> query, MemberSort sort)
    {
        var sorted = sort switch
        {
            MemberSort.JoinedAtAsc => query.OrderBy(member => member.JoinedAt),
            MemberSort.EmailAsc => query.OrderBy(member => member.Email),
            MemberSort.EmailDesc => query.OrderByDescending(member => member.Email),
            _ => query.OrderByDescending(member => member.JoinedAt),
        };
        return sorted.ThenBy(member => member.Id);
    }
}
