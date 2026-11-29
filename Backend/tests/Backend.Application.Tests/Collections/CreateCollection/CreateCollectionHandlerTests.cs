using AwesomeAssertions;
using Backend.Application.Collections.CreateCollection;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Collections;
using Backend.Domain.Common;
using Backend.Domain.Tenants;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Collections.CreateCollection;

public sealed class CreateCollectionHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    private CollectionCaller Caller => new(_host);

    [Fact]
    public async Task Creates_the_collection_with_a_manager_grant_for_its_creator()
    {
        var owner = await postgres.CreateTenantAsync();

        var result = await Caller.SendAsAsync(owner, new CreateCollectionCommand("Contracts", "Signed contracts"));

        result.Value.Should().BeEquivalentTo(new { Name = "Contracts", Description = "Signed contracts", Access = GrantLevel.Manager });
        (await _records.GrantsOnAsync(result.Value.Id)).Should().Equal((PrincipalType.User, owner.Id, GrantLevel.Manager));
    }

    [Fact]
    public async Task Records_the_creation_of_the_collection_and_of_its_grant()
    {
        var owner = await postgres.CreateTenantAsync();

        await Caller.SendAsAsync(owner, new CreateCollectionCommand("Contracts", null));

        (await _records.AuditEventsOfAsync(owner.ActiveTenantId)).Should().Equal(
            (AuditAction.CollectionCreated, AuditActorType.User, owner.Id),
            (AuditAction.GrantCreated, AuditActorType.User, owner.Id));
    }

    [Fact]
    public async Task Trims_the_name_and_stores_a_blank_description_as_none()
    {
        var owner = await postgres.CreateTenantAsync();

        var result = await Caller.SendAsAsync(owner, new CreateCollectionCommand("  Contracts  ", "   "));

        (await _records.CollectionAsync(result.Value.Id)).Should().Equal(("Contracts", (string?)null));
    }

    [Fact]
    public async Task Lets_an_administrator_create_a_collection()
    {
        var owner = await postgres.CreateTenantAsync();
        var admin = await postgres.CreateMemberAsync(owner, TenantRole.Admin);

        var result = await Caller.SendAsAsync(admin, new CreateCollectionCommand("Contracts", null));

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Fails_when_another_collection_has_the_name_ignoring_case()
    {
        var owner = await postgres.CreateTenantAsync();
        await postgres.CreateCollectionAsync(owner, name: "Contracts");

        var result = await Caller.SendAsAsync(owner, new CreateCollectionCommand("CONTRACTS", null));

        result.Error.Should().Be(CollectionErrors.NameAlreadyExists);
    }

    [Fact]
    public async Task Accepts_a_name_used_in_another_tenant()
    {
        var other = await postgres.CreateTenantAsync();
        await postgres.CreateCollectionAsync(other, name: "Contracts");
        var owner = await postgres.CreateTenantAsync();

        var result = await Caller.SendAsAsync(owner, new CreateCollectionCommand("Contracts", null));

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Fails_when_the_caller_is_a_member_of_the_tenant()
    {
        var owner = await postgres.CreateTenantAsync();
        var member = await postgres.CreateMemberAsync(owner);

        var result = await Caller.SendAsAsync(member, new CreateCollectionCommand("Contracts", null));

        result.Error.Should().Be(CollectionErrors.CreateForbidden);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Fails_with_the_invalid_field_when_the_name_is_blank(string name)
    {
        var owner = await postgres.CreateTenantAsync();

        var result = await Caller.SendAsAsync(owner, new CreateCollectionCommand(name, null));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(CreateCollectionCommand.Name), CollectionErrors.NameInvalidCode));
    }

    [Fact]
    public async Task Fails_with_the_invalid_fields_when_name_and_description_are_too_long()
    {
        var owner = await postgres.CreateTenantAsync();

        var result = await Caller.SendAsAsync(owner, new CreateCollectionCommand(
            new string('n', Collection.NameMaxLength + 1), new string('d', Collection.DescriptionMaxLength + 1)));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(CreateCollectionCommand.Name), CollectionErrors.NameInvalidCode),
            new FieldError(nameof(CreateCollectionCommand.Description), CollectionErrors.DescriptionInvalidCode));
    }

    [Fact]
    public async Task Fails_when_the_caller_is_anonymous()
    {
        var result = await _host.SendAsync(new CreateCollectionCommand("Contracts", null));

        result.Error.Should().Be(AccountErrors.SessionInvalid);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();
}
