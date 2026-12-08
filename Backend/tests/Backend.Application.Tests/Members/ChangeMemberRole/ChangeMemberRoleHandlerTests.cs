using AwesomeAssertions;
using Backend.Application.Members.ChangeMemberRole;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Tenants;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Members.ChangeMemberRole;

public sealed class ChangeMemberRoleHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    private MemberScenarios Members => new(_host, postgres, _records);

    [Fact]
    public async Task Changes_the_role_and_records_it()
    {
        var owner = await Members.CreateTenantAsync();
        var admin = await Members.AddMemberAsync(owner, TenantRole.Admin);
        var member = await Members.AddMemberAsync(owner);

        var result = await Members.SendAsAsync(admin, new ChangeMemberRoleCommand(member.MembershipId, TenantRole.Admin));

        result.IsSuccess.Should().BeTrue();
        (await _records.MembershipsOfAsync(member.UserId)).Should()
            .Contain(membership => membership.TenantId == owner.TenantId && membership.Role == TenantRole.Admin);
        (await _records.AuditEventsOfAsync(owner.TenantId)).Should().EndWith(
            (AuditAction.MembershipRoleChanged, AuditActorType.User, admin.UserId));
    }

    [Fact]
    public async Task Records_nothing_when_the_role_does_not_change()
    {
        var owner = await Members.CreateTenantAsync();
        var member = await Members.AddMemberAsync(owner);

        var result = await Members.SendAsAsync(owner, new ChangeMemberRoleCommand(member.MembershipId, TenantRole.Member));

        result.IsSuccess.Should().BeTrue();
        (await _records.AuditEventsOfAsync(owner.TenantId)).Should()
            .NotContain(audit => audit.Action == AuditAction.MembershipRoleChanged);
    }

    [Fact]
    public async Task Fails_on_the_role_field_when_the_role_is_owner()
    {
        var owner = await Members.CreateTenantAsync();
        var member = await Members.AddMemberAsync(owner);

        var result = await Members.SendAsAsync(owner, new ChangeMemberRoleCommand(member.MembershipId, TenantRole.Owner));

        result.Error.Fields.Select(field => (field.Field, field.Code)).Should().Equal(
            (nameof(ChangeMemberRoleCommand.Role), MembershipErrors.RoleInvalidCode));
    }

    [Fact]
    public async Task Fails_when_the_member_is_the_owner()
    {
        var owner = await Members.CreateTenantAsync();
        var admin = await Members.AddMemberAsync(owner, TenantRole.Admin);

        var result = await Members.SendAsAsync(admin, new ChangeMemberRoleCommand(owner.MembershipId, TenantRole.Member));

        result.Error.Should().Be(MembershipErrors.OwnerUnchangeable);
    }

    [Fact]
    public async Task Fails_when_the_member_is_the_caller()
    {
        var owner = await Members.CreateTenantAsync();
        var admin = await Members.AddMemberAsync(owner, TenantRole.Admin);

        var result = await Members.SendAsAsync(admin, new ChangeMemberRoleCommand(admin.MembershipId, TenantRole.Member));

        result.Error.Should().Be(MembershipErrors.OwnMembership);
    }

    [Fact]
    public async Task Fails_when_the_membership_belongs_to_another_tenant()
    {
        var other = await Members.CreateTenantAsync();
        var stranger = await Members.AddMemberAsync(other);
        var owner = await Members.CreateTenantAsync();

        var result = await Members.SendAsAsync(owner, new ChangeMemberRoleCommand(stranger.MembershipId, TenantRole.Admin));

        result.Error.Should().Be(MembershipErrors.NotFound);
    }

    [Fact]
    public async Task Fails_when_the_caller_is_a_member()
    {
        var owner = await Members.CreateTenantAsync();
        var member = await Members.AddMemberAsync(owner);
        var other = await Members.AddMemberAsync(owner);

        var result = await Members.SendAsAsync(member, new ChangeMemberRoleCommand(other.MembershipId, TenantRole.Admin));

        result.Error.Should().Be(MembershipErrors.ManageForbidden);
    }

    [Fact]
    public async Task Fails_when_the_caller_is_anonymous()
    {
        var result = await _host.SendAsync(new ChangeMemberRoleCommand(Guid.CreateVersion7(), TenantRole.Admin));

        result.Error.Should().Be(AccountErrors.SessionInvalid);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();
}
