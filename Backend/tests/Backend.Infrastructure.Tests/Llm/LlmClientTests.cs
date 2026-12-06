using AwesomeAssertions;
using Backend.Application;
using Backend.Application.Llm;
using Backend.Domain.Llm;
using Backend.Infrastructure.Llm;
using Backend.Testing;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace Backend.Infrastructure.Tests.Llm;

public sealed class LlmClientTests(PostgresFixture postgres) : IAsyncDisposable
{
    private const string ApiKey = "sk-ant-tenant-key-1234";

    private readonly LlmKeyProtector _keyProtector = new(new EphemeralDataProtectionProvider());

    private readonly RecordingLlmProviderClient _anthropic = new(LlmProvider.Anthropic);

    private readonly List<IAsyncDisposable> _disposables = [];

    public async ValueTask DisposeAsync()
    {
        foreach (var disposable in _disposables)
        {
            await disposable.DisposeAsync();
        }
    }

    [Fact]
    public async Task Verifies_a_key_with_the_client_of_its_provider()
    {
        var check = await CreateClient(new TestUser(), _anthropic)
            .CheckKeyAsync(LlmProvider.Anthropic, ApiKey, TestContext.Current.CancellationToken);

        check.Should().Be(LlmKeyCheck.Valid);
        _anthropic.CheckedKeys.Should().Equal(ApiKey);
    }

    [Fact]
    public async Task Fails_to_verify_a_key_of_a_provider_without_client()
    {
        var check = () => CreateClient(new TestUser())
            .CheckKeyAsync(LlmProvider.Anthropic, ApiKey, TestContext.Current.CancellationToken);

        await check.Should().ThrowAsync<ArgumentOutOfRangeException>();
    }

    [Fact]
    public async Task Sends_the_conversation_with_the_tenant_key_the_provider_model_the_output_limit_and_the_user_id()
    {
        var owner = await postgres.CreateTenantAsync();
        await StoreKeyAsync(owner);

        var response = await SendAsync(CreateClient(owner, _anthropic), TestLlmModels.Fast, new ChatOptions { MaxOutputTokens = 100 });

        response.Should().BeSameAs(RecordingLlmProviderClient.Reply);
        _anthropic.Requests.Should().Equal(new LlmProviderRequest(ApiKey, $"claude-{TestLlmModels.Fast}", 100, owner.Id));
    }

    [Fact]
    public async Task Fails_when_the_tenant_has_no_key_of_the_provider_of_the_model()
    {
        var owner = await postgres.CreateTenantAsync();

        var send = () => SendAsync(CreateClient(owner, _anthropic), TestLlmModels.Fast, new ChatOptions { MaxOutputTokens = 100 });

        await send.Should().ThrowAsync<InvalidOperationException>();
        _anthropic.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Fails_when_the_options_carry_no_output_limit()
    {
        var owner = await postgres.CreateTenantAsync();
        await StoreKeyAsync(owner);

        var send = () => SendAsync(CreateClient(owner, _anthropic), TestLlmModels.Fast, new ChatOptions());

        await send.Should().ThrowAsync<ArgumentException>();
        _anthropic.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Fails_when_the_model_is_not_in_the_catalog()
    {
        var owner = await postgres.CreateTenantAsync();

        var send = () => SendAsync(CreateClient(owner, _anthropic), "unknown-model", new ChatOptions { MaxOutputTokens = 100 });

        await send.Should().ThrowAsync<ArgumentException>();
        _anthropic.Requests.Should().BeEmpty();
    }

    private static Task<ChatResponse> SendAsync(LlmClient client, string modelId, ChatOptions options) =>
        client.GetResponseAsync(modelId, [new ChatMessage(ChatRole.User, "Hi")], options, TestContext.Current.CancellationToken);

    private async Task StoreKeyAsync(TestUser owner)
    {
        await using var dbContext = postgres.CreateDbContext(owner);
        dbContext.TenantLlmKeys.Add(TenantLlmKey.Create(
            owner.ActiveTenantId, LlmProvider.Anthropic, _keyProtector.Protect(ApiKey), "1234", DateTimeOffset.UnixEpoch));
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private LlmClient CreateClient(TestUser user, params ILlmProviderClient[] providerClients)
    {
        Dictionary<string, string?> settings = [];
        TestLlmModels.AddSettings(settings);
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(settings).Build());
        services.AddLlmModelCatalog();
        var provider = services.BuildServiceProvider();
        var dbContext = postgres.CreateDbContext(user);
        _disposables.Add(provider);
        _disposables.Add(dbContext);

        return new LlmClient(
            providerClients,
            provider.GetRequiredService<IOptions<LlmModelCatalogOptions>>(),
            dbContext,
            _keyProtector,
            user);
    }
}
