using System.Diagnostics;
using System.Text.Json;
using AwesomeAssertions;
using Backend.Application.Common.Abstractions;
using Backend.Domain.Audit;
using Backend.Domain.Tenants;
using Backend.Infrastructure.Audit;
using Backend.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Npgsql;
using Xunit;

namespace Backend.Infrastructure.Tests.Audit;

public sealed class AuditLogTests(PostgresFixture fixture)
{
    private const string InsufficientPrivilege = "42501";

    private static readonly DateTimeOffset Now = new(2026, 11, 23, 10, 30, 0, TimeSpan.Zero);

    [Fact]
    public async Task Records_the_action_of_the_current_user_in_the_active_tenant_when_changes_are_saved()
    {
        var owner = await fixture.CreateTenantAsync();
        var membershipId = Guid.CreateVersion7();
        using var activity = new Activity("audit-test").Start();

        await using (var context = fixture.CreateDbContext(owner))
        {
            new AuditLog(context, owner, new FakeTimeProvider(Now))
                .Record(AuditAction.MembershipCreated, membershipId, new MembershipCreatedMetadata(owner.Id, TenantRole.Admin));
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var reader = fixture.CreateDbContext(owner);
        var auditEvent = await reader.AuditEvents.SingleAsync(TestContext.Current.CancellationToken);
        auditEvent.Should().BeEquivalentTo(
            new
            {
                TenantId = owner.ActiveTenantId,
                ActorType = AuditActorType.User,
                ActorId = owner.Id,
                Action = AuditAction.MembershipCreated,
                EntityType = AuditEntityType.Membership,
                EntityId = membershipId,
                TraceId = activity.TraceId.ToHexString(),
                OccurredAt = Now,
            });
        auditEvent.Metadata.Deserialize<MembershipCreatedMetadata>().Should().Be(new MembershipCreatedMetadata(owner.Id, TenantRole.Admin));
    }

    [Fact]
    public async Task Records_the_system_as_actor_when_no_user_is_authenticated()
    {
        var owner = await fixture.CreateTenantAsync();
        var maintenance = new TestUser { TenantId = owner.ActiveTenantId };
        var systemActor = new SystemActor(maintenance);

        await using (var context = fixture.CreateDbContext(maintenance))
        {
            new AuditLog(context, systemActor, TimeProvider.System)
                .Record(AuditAction.TenantCreated, owner.ActiveTenantId, new TenantCreatedMetadata(owner.Id));
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var reader = fixture.CreateDbContext(owner);
        var auditEvent = await reader.AuditEvents.SingleAsync(TestContext.Current.CancellationToken);
        auditEvent.Should().BeEquivalentTo(new { ActorType = AuditActorType.System, ActorId = (Guid?)null });
    }

    [Fact]
    public async Task Fails_when_no_tenant_is_active()
    {
        var user = new TestUser();
        await using var context = fixture.CreateDbContext(user);

        var record = () => new AuditLog(context, user, TimeProvider.System)
            .Record(AuditAction.TenantCreated, Guid.CreateVersion7(), new TenantCreatedMetadata(user.Id));

        record.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public async Task Rejects_updates_of_recorded_events_by_the_application_role()
    {
        var owner = await fixture.CreateTenantAsync();
        await using (var context = fixture.CreateDbContext(owner))
        {
            new AuditLog(context, owner, TimeProvider.System)
                .Record(AuditAction.TenantCreated, owner.ActiveTenantId, new TenantCreatedMetadata(owner.Id));
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var update = fixture.CreateDbContext(owner);
        var tamper = () => update.AuditEvents.ExecuteUpdateAsync(
            setters => setters.SetProperty(auditEvent => auditEvent.ActorId, Guid.CreateVersion7()),
            TestContext.Current.CancellationToken);

        (await tamper.Should().ThrowAsync<PostgresException>()).Which.SqlState.Should().Be(InsufficientPrivilege);
    }

    private sealed class SystemActor(TestUser maintenance) : ICurrentUser
    {
        public Guid? UserId => null;

        public Guid? TenantId => maintenance.TenantId;

        public TenantRole? TenantRole => null;
    }
}
