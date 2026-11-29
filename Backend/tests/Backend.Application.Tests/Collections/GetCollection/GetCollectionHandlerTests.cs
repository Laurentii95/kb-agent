using AwesomeAssertions;
using Backend.Application.Collections.GetCollection;
using Backend.Domain.Collections;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Collections.GetCollection;

public sealed class GetCollectionHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(postgres);

    private CollectionCaller Caller => new(_host);

    [Fact]
    public async Task Returns_the_collection_with_the_access_of_the_caller()
    {
        var owner = await postgres.CreateTenantAsync();
        var member = await postgres.CreateMemberAsync(owner);
        var collection = await postgres.CreateCollectionAsync(owner, [(member, GrantLevel.Viewer)], name: "Contracts");

        var result = await Caller.SendAsAsync(member, new GetCollectionQuery(collection.Id));

        result.Value.Should().BeEquivalentTo(new
        {
            collection.Id,
            Name = "Contracts",
            Description = (string?)null,
            Access = GrantLevel.Viewer,
            collection.Version,
        });
    }

    [Fact]
    public async Task Fails_as_not_found_when_the_caller_has_no_grant_on_the_collection()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner);

        var result = await Caller.SendAsAsync(owner, new GetCollectionQuery(collection.Id));

        result.Error.Should().Be(CollectionErrors.NotFound);
    }

    [Fact]
    public async Task Fails_as_not_found_when_the_collection_belongs_to_another_tenant_than_the_active_one()
    {
        var owner = await postgres.CreateTenantAsync();
        var other = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(other, [(owner, GrantLevel.Manager)]);

        var result = await Caller.SendAsAsync(owner, new GetCollectionQuery(collection.Id));

        result.Error.Should().Be(CollectionErrors.NotFound);
    }

    [Fact]
    public async Task Fails_as_not_found_when_the_collection_does_not_exist()
    {
        var owner = await postgres.CreateTenantAsync();

        var result = await Caller.SendAsAsync(owner, new GetCollectionQuery(Guid.CreateVersion7()));

        result.Error.Should().Be(CollectionErrors.NotFound);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();
}
