using AwesomeAssertions;
using Backend.Application.Members.RemoveMember;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Tenants;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Members.RemoveMember;

public sealed class RemoveMemberHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    private MemberScenarios Members => new(_host, postgres, _records);

    [Fact]
    public async Task Removes_the_member_with_their_grants_and_records_it()
    {
        var owner = await Members.CreateTenantAsync();
        var member = await Members.AddMemberAsync(owner);
        var other = await Members.AddMemberAsync(owner);
        var collection = await Members.CreateCollectionGrantedToAsync(owner, member);
        var shared = await Members.CreateCollectionGrantedToAsync(owner, other);

        var result = await Members.SendAsAsync(owner, new RemoveMemberCommand(member.MembershipId));

        result.IsSuccess.Should().BeTrue();
        (await _records.MembershipsOfAsync(member.UserId)).Should().NotContain(membership => membership.TenantId == owner.TenantId);
        (await _records.GrantsOnAsync(collection.Id)).Should().BeEmpty();
        (await _records.GrantsOnAsync(shared.Id)).Should().ContainSingle();
        (await _records.AuditEventsOfAsync(owner.TenantId)).Should().EndWith(
            (AuditAction.MembershipRemoved, AuditActorType.User, owner.UserId));
    }

    [Fact]
    public async Task Keeps_the_memberships_of_the_user_in_their_other_tenants()
    {
        var owner = await Members.CreateTenantAsync();
        var member = await Members.AddMemberAsync(owner);

        await Members.SendAsAsync(owner, new RemoveMemberCommand(member.MembershipId));

        (await _records.MembershipsOfAsync(member.UserId)).Should().ContainSingle()
            .Which.Role.Should().Be(TenantRole.Owner);
    }

    [Fact]
    public async Task Fails_when_the_member_is_the_owner()
    {
        var owner = await Members.CreateTenantAsync();
        var admin = await Members.AddMemberAsync(owner, TenantRole.Admin);

        var result = await Members.SendAsAsync(admin, new RemoveMemberCommand(owner.MembershipId));

        result.Error.Should().Be(MembershipErrors.OwnerUnchangeable);
    }

    [Fact]
    public async Task Fails_when_the_member_is_the_caller()
    {
        var owner = await Members.CreateTenantAsync();
        var admin = await Members.AddMemberAsync(owner, TenantRole.Admin);

        var result = await Members.SendAsAsync(admin, new RemoveMemberCommand(admin.MembershipId));

        result.Error.Should().Be(MembershipErrors.OwnMembership);
    }

    [Fact]
    public async Task Fails_when_the_membership_belongs_to_another_tenant()
    {
        var other = await Members.CreateTenantAsync();
        var stranger = await Members.AddMemberAsync(other);
        var owner = await Members.CreateTenantAsync();

        var result = await Members.SendAsAsync(owner, new RemoveMemberCommand(stranger.MembershipId));

        result.Error.Should().Be(MembershipErrors.NotFound);
        (await _records.MembershipsOfAsync(stranger.UserId)).Should().Contain(membership => membership.TenantId == other.TenantId);
    }

    [Fact]
    public async Task Fails_when_the_caller_is_a_member()
    {
        var owner = await Members.CreateTenantAsync();
        var member = await Members.AddMemberAsync(owner);
        var other = await Members.AddMemberAsync(owner);

        var result = await Members.SendAsAsync(member, new RemoveMemberCommand(other.MembershipId));

        result.Error.Should().Be(MembershipErrors.ManageForbidden);
    }

    [Fact]
    public async Task Fails_when_the_caller_is_anonymous()
    {
        var result = await _host.SendAsync(new RemoveMemberCommand(Guid.CreateVersion7()));

        result.Error.Should().Be(AccountErrors.SessionInvalid);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();
}
