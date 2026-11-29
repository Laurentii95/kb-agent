using AwesomeAssertions;
using Backend.Application.Collections.DeleteCollection;
using Backend.Domain.Audit;
using Backend.Domain.Collections;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Collections.DeleteCollection;

public sealed class DeleteCollectionHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    private CollectionCaller Caller => new(_host);

    [Fact]
    public async Task Deletes_the_collection_and_its_grants()
    {
        var owner = await postgres.CreateTenantAsync();
        var member = await postgres.CreateMemberAsync(owner);
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager), (member, GrantLevel.Viewer)]);

        var result = await Caller.SendAsAsync(owner, new DeleteCollectionCommand(collection.Id));

        result.IsSuccess.Should().BeTrue();
        (await _records.CollectionAsync(collection.Id)).Should().BeEmpty();
        (await _records.GrantsOnAsync(collection.Id)).Should().BeEmpty();
    }

    [Fact]
    public async Task Records_the_deletion()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);

        await Caller.SendAsAsync(owner, new DeleteCollectionCommand(collection.Id));

        (await _records.AuditEventsOfAsync(owner.ActiveTenantId)).Should().Equal(
            (AuditAction.CollectionDeleted, AuditActorType.User, owner.Id));
    }

    [Fact]
    public async Task Fails_as_forbidden_when_the_caller_is_not_a_manager_of_the_collection()
    {
        var owner = await postgres.CreateTenantAsync();
        var member = await postgres.CreateMemberAsync(owner);
        var collection = await postgres.CreateCollectionAsync(owner, [(member, GrantLevel.Viewer)]);

        var result = await Caller.SendAsAsync(member, new DeleteCollectionCommand(collection.Id));

        result.Error.Should().Be(CollectionErrors.ManageForbidden);
        (await _records.CollectionAsync(collection.Id)).Should().HaveCount(1);
    }

    [Fact]
    public async Task Fails_with_a_conflict_when_the_collection_holds_documents()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);
        await postgres.CreateDocumentAsync(owner, collection);

        var result = await Caller.SendAsAsync(owner, new DeleteCollectionCommand(collection.Id));

        result.Error.Should().Be(CollectionErrors.NotEmpty);
        (await _records.CollectionAsync(collection.Id)).Should().HaveCount(1);
    }

    [Fact]
    public async Task Fails_as_not_found_when_the_caller_has_no_grant_on_the_collection()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner);

        var result = await Caller.SendAsAsync(owner, new DeleteCollectionCommand(collection.Id));

        result.Error.Should().Be(CollectionErrors.NotFound);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();
}
