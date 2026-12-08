using AwesomeAssertions;
using Backend.Application.Audit;
using Backend.Application.Audit.SearchAuditEvents;
using Backend.Application.Common.Paging;
using Backend.Application.Tests.Members;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Collections;
using Backend.Domain.Tenants;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Audit.SearchAuditEvents;

public sealed class SearchAuditEventsHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private static readonly DateTimeOffset Start = new(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly ApplicationHost _host = new(postgres);

    private MemberScenarios Members => new(_host, postgres, new DatabaseRecords(postgres));

    [Fact]
    public async Task Returns_the_events_with_the_address_of_their_actor()
    {
        var owner = await Members.CreateTenantAsync();
        var admin = await Members.AddMemberAsync(owner, TenantRole.Admin);
        var erasedUserId = Guid.CreateVersion7();
        var byOwner = await RecordAsync(owner, (AuditActorType.User, owner.UserId), AuditAction.CollectionCreated, Start);
        var byAdmin = await RecordAsync(owner, (AuditActorType.User, admin.UserId), AuditAction.CollectionCreated, Start.AddMinutes(1));
        var bySystem = await RecordAsync(owner, (AuditActorType.System, null), AuditAction.CollectionCreated, Start.AddMinutes(2));
        var byErased = await RecordAsync(owner, (AuditActorType.User, erasedUserId), AuditAction.CollectionCreated, Start.AddMinutes(3));

        var result = await Members.SendAsAsync(owner, Search(from: Start, sort: AuditEventSort.OccurredAtAsc));

        result.Value.Items.Should().BeEquivalentTo(
            [
                Expected(byOwner, owner, AuditActorType.User, owner.Email, Start),
                Expected(byAdmin, owner, AuditActorType.User, admin.Email, Start.AddMinutes(1)),
                Expected(bySystem, owner, AuditActorType.System, null, Start.AddMinutes(2)),
                Expected(byErased, owner, AuditActorType.User, null, Start.AddMinutes(3)),
            ],
            options => options.WithStrictOrdering());
        result.Value.TotalCount.Should().Be(4);
    }

    [Fact]
    public async Task Sorts_the_newest_events_first_by_default()
    {
        var owner = await Members.CreateTenantAsync();
        var older = await RecordAsync(owner, (AuditActorType.User, owner.UserId), AuditAction.CollectionCreated, Start);
        var newer = await RecordAsync(owner, (AuditActorType.User, owner.UserId), AuditAction.CollectionCreated, Start.AddDays(1));

        var result = await Members.SendAsAsync(owner, Search(from: Start));

        result.Value.Items.Select(item => item.Id).Should().Equal(newer, older);
    }

    [Fact]
    public async Task Filters_by_action_time_range_and_actor_address()
    {
        var owner = await Members.CreateTenantAsync();
        var admin = await Members.AddMemberAsync(owner, TenantRole.Admin);
        var deleted = await RecordAsync(owner, (AuditActorType.User, owner.UserId), AuditAction.CollectionDeleted, Start);
        await RecordAsync(owner, (AuditActorType.User, owner.UserId), AuditAction.CollectionCreated, Start);
        var byAdmin = await RecordAsync(owner, (AuditActorType.User, admin.UserId), AuditAction.CollectionCreated, Start.AddDays(1));
        await RecordAsync(owner, (AuditActorType.User, owner.UserId), AuditAction.CollectionCreated, Start.AddDays(2));

        var byAction = await Members.SendAsAsync(owner, Search([AuditAction.CollectionDeleted], from: Start));
        var byTime = await Members.SendAsAsync(owner, Search(from: Start.AddDays(1), to: Start.AddDays(2)));
        var byAddress = await Members.SendAsAsync(owner, Search(from: Start, search: $"  {admin.Email.ToUpperInvariant()} "));

        byAction.Value.Items.Select(item => item.Id).Should().Equal(deleted);
        byTime.Value.Items.Select(item => item.Id).Should().Equal(byAdmin);
        byAddress.Value.Items.Select(item => item.Id).Should().Equal(byAdmin);
    }

    [Fact]
    public async Task Lets_an_administrator_read_the_audit_trail_of_their_tenant_only()
    {
        var owner = await Members.CreateTenantAsync();
        var admin = await Members.AddMemberAsync(owner, TenantRole.Admin);
        var other = await Members.CreateTenantAsync();
        var own = await RecordAsync(owner, (AuditActorType.User, owner.UserId), AuditAction.CollectionCreated, Start);
        await RecordAsync(other, (AuditActorType.User, other.UserId), AuditAction.CollectionCreated, Start);

        var result = await Members.SendAsAsync(admin, Search(from: Start));

        result.Value.Items.Select(item => item.Id).Should().Equal(own);
    }

    [Fact]
    public async Task Fails_when_the_action_filter_is_unknown()
    {
        var owner = await Members.CreateTenantAsync();

        var result = await Members.SendAsAsync(owner, Search([(AuditAction)999]));

        result.Error.Fields.Select(field => field.Code).Should().Equal(AuditErrors.ActionFilterInvalidCode);
    }

    [Fact]
    public async Task Fails_when_the_time_range_does_not_end_after_its_start()
    {
        var owner = await Members.CreateTenantAsync();

        var result = await Members.SendAsAsync(owner, Search(from: Start, to: Start));

        result.Error.Fields.Select(field => field.Code).Should().Equal(AuditErrors.OccurredRangeInvalidCode);
    }

    [Fact]
    public async Task Fails_when_the_caller_is_a_member()
    {
        var owner = await Members.CreateTenantAsync();
        var member = await Members.AddMemberAsync(owner);

        var result = await Members.SendAsAsync(member, Search());

        result.Error.Should().Be(AuditErrors.ReadForbidden);
    }

    [Fact]
    public async Task Fails_when_the_caller_is_anonymous()
    {
        var result = await _host.SendAsync(Search());

        result.Error.Should().Be(AccountErrors.SessionInvalid);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    private static SearchAuditEventsQuery Search(
        IReadOnlyList<AuditAction>? action = null,
        DateTimeOffset? from = null,
        DateTimeOffset? to = null,
        string? search = null,
        AuditEventSort sort = SearchAuditEventsQuery.DefaultSort) =>
        new(action, from, to, search, new PageRequest(PageRequest.DefaultOffset, PageRequest.DefaultLimit), sort);

    private static AuditEventDto Expected(
        Guid id, TenantUser inTenantOf, AuditActorType actorType, string? actorEmail, DateTimeOffset occurredAt) =>
        new(id, actorType, actorEmail, AuditAction.CollectionCreated, AuditEntityType.Collection, inTenantOf.TenantId, occurredAt);

    private async Task<Guid> RecordAsync(
        TenantUser inTenantOf, (AuditActorType Type, Guid? Id) actor, AuditAction action, DateTimeOffset occurredAt)
    {
        var auditEvent = AuditEvent.Create(
            inTenantOf.TenantId, actor, action, inTenantOf.TenantId, new CollectionCreatedMetadata(), null, occurredAt);
        await using var context = postgres.CreateDbContext(
            new TestUser { TenantId = inTenantOf.TenantId, TenantRole = TenantRole.Owner });
        context.AuditEvents.Add(auditEvent);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        return auditEvent.Id;
    }
}
