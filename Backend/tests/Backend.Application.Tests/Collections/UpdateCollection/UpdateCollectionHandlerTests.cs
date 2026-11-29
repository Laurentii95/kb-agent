using AwesomeAssertions;
using Backend.Application.Collections.UpdateCollection;
using Backend.Domain.Audit;
using Backend.Domain.Collections;
using Backend.Domain.Common;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Collections.UpdateCollection;

public sealed class UpdateCollectionHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    private CollectionCaller Caller => new(_host);

    [Fact]
    public async Task Saves_the_new_name_and_description_with_a_new_version()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);

        var result = await Caller.SendAsAsync(
            owner, new UpdateCollectionCommand(collection.Id, "Contracts", "Signed contracts", collection.Version));

        result.Value.Version.Should().NotBe(collection.Version);
        (await _records.CollectionAsync(collection.Id)).Should().Equal(("Contracts", "Signed contracts"));
        (await _records.AuditEventsOfAsync(owner.ActiveTenantId)).Should().Equal(
            (AuditAction.CollectionUpdated, AuditActorType.User, owner.Id));
    }

    [Fact]
    public async Task Accepts_the_same_name_with_a_different_case()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)], name: "contracts");

        var result = await Caller.SendAsAsync(owner, new UpdateCollectionCommand(collection.Id, "Contracts", null, collection.Version));

        result.Value.Name.Should().Be("Contracts");
    }

    [Fact]
    public async Task Fails_with_a_conflict_when_the_collection_changed_after_the_caller_read_it()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);
        await Caller.SendAsAsync(owner, new UpdateCollectionCommand(collection.Id, "First", null, collection.Version));

        var result = await Caller.SendAsAsync(owner, new UpdateCollectionCommand(collection.Id, "Second", null, collection.Version));

        result.Error.Should().Be(CommonErrors.ConcurrencyConflict);
    }

    [Fact]
    public async Task Fails_with_a_conflict_when_another_collection_has_the_name()
    {
        var owner = await postgres.CreateTenantAsync();
        await postgres.CreateCollectionAsync(owner, name: "Invoices");
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);

        var result = await Caller.SendAsAsync(owner, new UpdateCollectionCommand(collection.Id, "invoices", null, collection.Version));

        result.Error.Should().Be(CollectionErrors.NameAlreadyExists);
    }

    [Fact]
    public async Task Fails_as_forbidden_when_the_caller_is_not_a_manager_of_the_collection()
    {
        var owner = await postgres.CreateTenantAsync();
        var member = await postgres.CreateMemberAsync(owner);
        var collection = await postgres.CreateCollectionAsync(owner, [(member, GrantLevel.Contributor)]);

        var result = await Caller.SendAsAsync(member, new UpdateCollectionCommand(collection.Id, "Contracts", null, collection.Version));

        result.Error.Should().Be(CollectionErrors.ManageForbidden);
    }

    [Fact]
    public async Task Fails_as_not_found_when_the_caller_has_no_grant_on_the_collection()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner);

        var result = await Caller.SendAsAsync(owner, new UpdateCollectionCommand(collection.Id, "Contracts", null, collection.Version));

        result.Error.Should().Be(CollectionErrors.NotFound);
    }

    [Fact]
    public async Task Fails_with_the_invalid_field_when_the_name_is_blank()
    {
        var owner = await postgres.CreateTenantAsync();

        var result = await Caller.SendAsAsync(owner, new UpdateCollectionCommand(Guid.CreateVersion7(), " ", null, 0));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(UpdateCollectionCommand.Name), CollectionErrors.NameInvalidCode));
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();
}
