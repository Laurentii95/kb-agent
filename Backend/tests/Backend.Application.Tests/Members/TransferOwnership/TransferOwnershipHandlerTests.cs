using AwesomeAssertions;
using Backend.Application.Members.TransferOwnership;
using Backend.Application.Tests.Accounts;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Tenants;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Members.TransferOwnership;

public sealed class TransferOwnershipHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    private MemberScenarios Members => new(_host, postgres, _records);

    [Fact]
    public async Task Makes_the_member_the_owner_and_the_previous_owner_an_administrator()
    {
        var owner = await Members.CreateTenantAsync();
        var member = await Members.AddMemberAsync(owner);

        var result = await Members.SendAsAsync(owner, Transfer(member));

        result.IsSuccess.Should().BeTrue();
        (await RoleInTenantAsync(owner)).Should().Be(TenantRole.Admin);
        (await RoleInTenantAsync(member)).Should().Be(TenantRole.Owner);
        (await _records.AuditEventsOfAsync(owner.TenantId)).Should().EndWith(
            (AuditAction.OwnershipTransferred, AuditActorType.User, owner.UserId));
    }

    [Fact]
    public async Task Fails_without_changes_when_the_password_is_wrong()
    {
        var owner = await Members.CreateTenantAsync();
        var member = await Members.AddMemberAsync(owner);

        var result = await Members.SendAsAsync(owner, new TransferOwnershipCommand(member.MembershipId, "Wrong-password-1"));

        result.Error.Should().Be(AccountErrors.PasswordIncorrect);
        (await RoleInTenantAsync(owner)).Should().Be(TenantRole.Owner);
        (await RoleInTenantAsync(member)).Should().Be(TenantRole.Member);
    }

    [Fact]
    public async Task Fails_when_the_caller_is_an_administrator()
    {
        var owner = await Members.CreateTenantAsync();
        var admin = await Members.AddMemberAsync(owner, TenantRole.Admin);
        var member = await Members.AddMemberAsync(owner);

        var result = await Members.SendAsAsync(admin, Transfer(member));

        result.Error.Should().Be(MembershipErrors.TransferForbidden);
    }

    [Fact]
    public async Task Fails_when_the_member_is_the_caller()
    {
        var owner = await Members.CreateTenantAsync();

        var result = await Members.SendAsAsync(owner, Transfer(owner));

        result.Error.Should().Be(MembershipErrors.OwnMembership);
    }

    [Fact]
    public async Task Fails_when_the_membership_belongs_to_another_tenant()
    {
        var other = await Members.CreateTenantAsync();
        var stranger = await Members.AddMemberAsync(other);
        var owner = await Members.CreateTenantAsync();

        var result = await Members.SendAsAsync(owner, Transfer(stranger));

        result.Error.Should().Be(MembershipErrors.NotFound);
        (await RoleInTenantAsync(stranger)).Should().Be(TenantRole.Member);
    }

    [Fact]
    public async Task Fails_on_the_password_field_when_the_password_is_empty()
    {
        var owner = await Members.CreateTenantAsync();
        var member = await Members.AddMemberAsync(owner);

        var result = await Members.SendAsAsync(owner, new TransferOwnershipCommand(member.MembershipId, string.Empty));

        result.Error.Fields.Select(field => field.Field).Should().Equal(nameof(TransferOwnershipCommand.Password));
    }

    [Fact]
    public async Task Fails_when_the_caller_is_anonymous()
    {
        var result = await _host.SendAsync(new TransferOwnershipCommand(Guid.CreateVersion7(), AccountScenarios.Password));

        result.Error.Should().Be(AccountErrors.SessionInvalid);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    private static TransferOwnershipCommand Transfer(TenantUser newOwner) =>
        new(newOwner.MembershipId, AccountScenarios.Password);

    private async Task<TenantRole> RoleInTenantAsync(TenantUser user) =>
        (await _records.MembershipsOfAsync(user.UserId)).Single(membership => membership.TenantId == user.TenantId).Role;
}
