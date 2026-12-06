using AwesomeAssertions;
using Backend.Application.Llm.GetLlmSettings;
using Backend.Application.Llm.RemoveLlmProviderKey;
using Backend.Application.Llm.SetLlmProviderKey;
using Backend.Application.Llm.UpdateLlmSettings;
using Backend.Domain.Accounts;
using Backend.Domain.Llm;
using Backend.Domain.Tenants;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Llm.GetLlmSettings;

public sealed class GetLlmSettingsHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(postgres);

    private LlmCaller Caller => new(_host);

    [Fact]
    public async Task Returns_every_provider_without_a_key_and_no_model_when_the_tenant_has_no_key()
    {
        var owner = await postgres.CreateTenantAsync();

        var result = await Caller.SendAsAsync(owner, new GetLlmSettingsQuery());

        result.Value.Should().BeEquivalentTo(new LlmSettingsDto(
            [
                new LlmProviderKeyDto(LlmProvider.Anthropic, KeySuffix: null, UpdatedAt: null, PaidTierRequired: false),
                new LlmProviderKeyDto(LlmProvider.OpenAI, KeySuffix: null, UpdatedAt: null, PaidTierRequired: false),
                new LlmProviderKeyDto(LlmProvider.Gemini, KeySuffix: null, UpdatedAt: null, PaidTierRequired: true),
            ],
            DefaultModelId: null,
            Models: [],
            EnabledModelIds: [],
            CanManageKeys: true));
    }

    [Fact]
    public async Task Returns_the_last_characters_of_the_key_and_the_models_of_its_provider_none_enabled()
    {
        var owner = await postgres.CreateTenantAsync();
        await Caller.SetUpAsync(owner);

        var result = await Caller.SendAsAsync(owner, new GetLlmSettingsQuery());

        result.Value.ProviderKeys.Select(key => (key.Provider, key.KeySuffix))
            .Should().Equal((LlmProvider.Anthropic, "1234"), (LlmProvider.OpenAI, (string?)null), (LlmProvider.Gemini, (string?)null));
        result.Value.Models.Should().Equal(
            new LlmModelDto(TestLlmModels.Fast, LlmProvider.Anthropic, "Test Fast", LlmModelCategory.Fast),
            new LlmModelDto(TestLlmModels.Advanced, LlmProvider.Anthropic, "Test Advanced", LlmModelCategory.Advanced));
        result.Value.EnabledModelIds.Should().BeEmpty();
    }

    [Fact]
    public async Task Returns_the_enabled_models_and_the_default_model()
    {
        var owner = await postgres.CreateTenantAsync();
        await Caller.SetUpAsync(owner);
        await Caller.SendAsAsync(owner, new UpdateLlmSettingsCommand([TestLlmModels.Advanced, TestLlmModels.Fast], TestLlmModels.Advanced));

        var result = await Caller.SendAsAsync(owner, new GetLlmSettingsQuery());

        result.Value.Should().BeEquivalentTo(new
        {
            DefaultModelId = TestLlmModels.Advanced,
            EnabledModelIds = new[] { TestLlmModels.Fast, TestLlmModels.Advanced },
        });
    }

    [Fact]
    public async Task Returns_neither_the_enabled_models_nor_the_default_model_of_a_provider_whose_key_was_removed()
    {
        var owner = await postgres.CreateTenantAsync();
        await Caller.SetUpAsync(owner);
        await Caller.SendAsAsync(owner, new SetLlmProviderKeyCommand(LlmProvider.OpenAI, LlmCaller.ApiKey, PaidTierConfirmed: false));
        await Caller.SendAsAsync(owner, new UpdateLlmSettingsCommand([TestLlmModels.Fast, TestLlmModels.OpenAI], TestLlmModels.OpenAI));
        await Caller.SendAsAsync(owner, new RemoveLlmProviderKeyCommand(LlmProvider.OpenAI));

        var result = await Caller.SendAsAsync(owner, new GetLlmSettingsQuery());

        result.Value.Should().BeEquivalentTo(new { DefaultModelId = (string?)null, EnabledModelIds = new[] { TestLlmModels.Fast } });
    }

    [Fact]
    public async Task Returns_no_key_of_another_tenant()
    {
        var other = await postgres.CreateTenantAsync();
        await Caller.SetUpAsync(other, TestLlmModels.Fast);
        var owner = await postgres.CreateTenantAsync();

        var result = await Caller.SendAsAsync(owner, new GetLlmSettingsQuery());

        result.Value.Should().BeEquivalentTo(
            new { DefaultModelId = (string?)null, Models = Array.Empty<LlmModelDto>(), EnabledModelIds = Array.Empty<string>() });
        result.Value.ProviderKeys.Should().OnlyContain(key => key.KeySuffix == null);
    }

    [Fact]
    public async Task Lets_an_administrator_read_the_settings_without_managing_the_keys()
    {
        var owner = await postgres.CreateTenantAsync();
        var admin = await postgres.CreateMemberAsync(owner, TenantRole.Admin);

        var result = await Caller.SendAsAsync(admin, new GetLlmSettingsQuery());

        result.Value.CanManageKeys.Should().BeFalse();
    }

    [Fact]
    public async Task Fails_when_the_caller_is_a_member_of_the_tenant()
    {
        var owner = await postgres.CreateTenantAsync();
        var member = await postgres.CreateMemberAsync(owner);

        var result = await Caller.SendAsAsync(member, new GetLlmSettingsQuery());

        result.Error.Should().Be(LlmErrors.SettingsForbidden);
    }

    [Fact]
    public async Task Fails_when_the_caller_is_anonymous()
    {
        var result = await _host.SendAsync(new GetLlmSettingsQuery());

        result.Error.Should().Be(AccountErrors.SessionInvalid);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();
}
