using AwesomeAssertions;
using Backend.Application.Llm;
using Backend.Application.Llm.SetLlmProviderKey;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using Backend.Domain.Llm;
using Backend.Domain.Tenants;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Llm.SetLlmProviderKey;

public sealed class SetLlmProviderKeyHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private const string ApiKey = "sk-ant-api-key-abcd";

    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    private LlmCaller Caller => new(_host);

    [Fact]
    public async Task Stores_the_key_encrypted_with_only_its_last_characters_in_clear()
    {
        var owner = await postgres.CreateTenantAsync();

        var result = await Caller.SendAsAsync(owner, new SetLlmProviderKeyCommand(LlmProvider.Anthropic, ApiKey, PaidTierConfirmed: false));

        result.IsSuccess.Should().BeTrue();
        var key = (await _records.LlmKeysOfAsync(owner.ActiveTenantId)).Should().ContainSingle().Subject;
        (key.Provider, key.KeySuffix).Should().Be((LlmProvider.Anthropic, "abcd"));
        key.ProtectedKey.Should().NotContain(ApiKey);
    }

    [Fact]
    public async Task Verifies_the_trimmed_key_with_its_provider()
    {
        var owner = await postgres.CreateTenantAsync();

        await Caller.SendAsAsync(owner, new SetLlmProviderKeyCommand(LlmProvider.Anthropic, $"  {ApiKey}  ", PaidTierConfirmed: false));

        _host.LlmClient.CheckedKeys.Should().Equal((LlmProvider.Anthropic, ApiKey));
    }

    [Fact]
    public async Task Replaces_the_previous_key_of_the_provider()
    {
        var owner = await postgres.CreateTenantAsync();
        await Caller.SetUpAsync(owner);

        await Caller.SendAsAsync(owner, new SetLlmProviderKeyCommand(LlmProvider.Anthropic, ApiKey, PaidTierConfirmed: false));

        (await _records.LlmKeysOfAsync(owner.ActiveTenantId)).Should().ContainSingle().Which.KeySuffix.Should().Be("abcd");
    }

    [Fact]
    public async Task Records_that_the_key_was_set()
    {
        var owner = await postgres.CreateTenantAsync();

        await Caller.SendAsAsync(owner, new SetLlmProviderKeyCommand(LlmProvider.Anthropic, ApiKey, PaidTierConfirmed: false));

        (await _records.AuditEventsOfAsync(owner.ActiveTenantId)).Should().Equal(
            (AuditAction.LlmProviderKeySet, AuditActorType.User, owner.Id));
    }

    [Fact]
    public async Task Fails_on_the_key_field_and_stores_nothing_when_the_provider_rejects_the_key()
    {
        var owner = await postgres.CreateTenantAsync();
        _host.LlmClient.KeyCheck = LlmKeyCheck.Rejected;

        var result = await Caller.SendAsAsync(owner, new SetLlmProviderKeyCommand(LlmProvider.Anthropic, ApiKey, PaidTierConfirmed: false));

        result.Error.Fields.Should().Equal(new FieldError(nameof(SetLlmProviderKeyCommand.ApiKey), LlmErrors.ApiKeyRejectedCode));
        (await _records.LlmKeysOfAsync(owner.ActiveTenantId)).Should().BeEmpty();
    }

    [Fact]
    public async Task Fails_when_the_provider_cannot_be_reached()
    {
        var owner = await postgres.CreateTenantAsync();
        _host.LlmClient.KeyCheck = LlmKeyCheck.Unavailable;

        var result = await Caller.SendAsAsync(owner, new SetLlmProviderKeyCommand(LlmProvider.Anthropic, ApiKey, PaidTierConfirmed: false));

        result.Error.Should().Be(LlmErrors.ProviderUnavailable);
    }

    [Fact]
    public async Task Fails_without_verifying_the_key_when_the_caller_is_an_administrator()
    {
        var owner = await postgres.CreateTenantAsync();
        var admin = await postgres.CreateMemberAsync(owner, TenantRole.Admin);

        var result = await Caller.SendAsAsync(admin, new SetLlmProviderKeyCommand(LlmProvider.Anthropic, ApiKey, PaidTierConfirmed: false));

        result.Error.Should().Be(LlmErrors.KeysForbidden);
        _host.LlmClient.CheckedKeys.Should().BeEmpty();
    }

    [Theory]
    [InlineData("       ")]
    [InlineData("sk-1234")]
    public async Task Fails_with_the_invalid_field_when_the_key_is_too_short(string apiKey)
    {
        var owner = await postgres.CreateTenantAsync();

        var result = await Caller.SendAsAsync(owner, new SetLlmProviderKeyCommand(LlmProvider.Anthropic, apiKey, PaidTierConfirmed: false));

        result.Error.Fields.Should().Equal(new FieldError(nameof(SetLlmProviderKeyCommand.ApiKey), LlmErrors.ApiKeyInvalidCode));
    }

    [Fact]
    public async Task Fails_with_the_invalid_field_when_the_key_is_too_long()
    {
        var owner = await postgres.CreateTenantAsync();

        var result = await Caller.SendAsAsync(
            owner, new SetLlmProviderKeyCommand(LlmProvider.Anthropic, new string('k', LlmRules.ApiKeyMaxLength + 1), PaidTierConfirmed: false));

        result.Error.Fields.Should().Equal(new FieldError(nameof(SetLlmProviderKeyCommand.ApiKey), LlmErrors.ApiKeyInvalidCode));
    }

    [Fact]
    public async Task Fails_with_the_invalid_field_when_the_provider_is_not_supported()
    {
        var owner = await postgres.CreateTenantAsync();
        const LlmProvider Unsupported = (LlmProvider)99;

        var result = await Caller.SendAsAsync(owner, new SetLlmProviderKeyCommand(Unsupported, ApiKey, PaidTierConfirmed: false));

        result.Error.Fields.Should().Equal(new FieldError(nameof(SetLlmProviderKeyCommand.Provider), LlmErrors.ProviderInvalidCode));
    }

    [Fact]
    public async Task Stores_a_gemini_key_the_owner_confirmed_belongs_to_a_paid_project()
    {
        var owner = await postgres.CreateTenantAsync();

        var result = await Caller.SendAsAsync(owner, new SetLlmProviderKeyCommand(LlmProvider.Gemini, ApiKey, PaidTierConfirmed: true));

        result.IsSuccess.Should().BeTrue();
        (await _records.LlmKeysOfAsync(owner.ActiveTenantId)).Should().ContainSingle().Which.Provider.Should().Be(LlmProvider.Gemini);
    }

    [Fact]
    public async Task Fails_without_verifying_a_gemini_key_when_the_paid_tier_is_not_confirmed()
    {
        var owner = await postgres.CreateTenantAsync();

        var result = await Caller.SendAsAsync(owner, new SetLlmProviderKeyCommand(LlmProvider.Gemini, ApiKey, PaidTierConfirmed: false));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(SetLlmProviderKeyCommand.PaidTierConfirmed), LlmErrors.PaidTierUnconfirmedCode));
        _host.LlmClient.CheckedKeys.Should().BeEmpty();
    }

    [Fact]
    public async Task Fails_when_the_caller_is_anonymous()
    {
        var result = await _host.SendAsync(new SetLlmProviderKeyCommand(LlmProvider.Anthropic, ApiKey, PaidTierConfirmed: false));

        result.Error.Should().Be(AccountErrors.SessionInvalid);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();
}
