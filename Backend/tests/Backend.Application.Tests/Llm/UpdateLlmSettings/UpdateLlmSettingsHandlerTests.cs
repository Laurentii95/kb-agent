using AwesomeAssertions;
using Backend.Application.Llm.RemoveLlmProviderKey;
using Backend.Application.Llm.SetLlmProviderKey;
using Backend.Application.Llm.UpdateLlmSettings;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using Backend.Domain.Llm;
using Backend.Domain.Tenants;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Llm.UpdateLlmSettings;

public sealed class UpdateLlmSettingsHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    private LlmCaller Caller => new(_host);

    [Fact]
    public async Task Saves_the_enabled_models_and_the_default_model_and_records_both_changes()
    {
        var owner = await postgres.CreateTenantAsync();
        await Caller.SetUpAsync(owner);

        var result = await Caller.SendAsAsync(
            owner, new UpdateLlmSettingsCommand([TestLlmModels.Fast, TestLlmModels.Advanced], TestLlmModels.Advanced));

        result.IsSuccess.Should().BeTrue();
        (await _records.EnabledLlmModelsOfAsync(owner.ActiveTenantId)).Should().Equal(TestLlmModels.Advanced, TestLlmModels.Fast);
        (await _records.DefaultLlmModelOfAsync(owner.ActiveTenantId)).Should().Equal(TestLlmModels.Advanced);
        (await _records.AuditEventsOfAsync(owner.ActiveTenantId)).Select(auditEvent => auditEvent.Action)
            .Should().EndWith([AuditAction.EnabledLlmModelsChanged, AuditAction.DefaultLlmModelChanged]);
    }

    [Fact]
    public async Task Disables_every_model_and_unsets_the_default_model()
    {
        var owner = await postgres.CreateTenantAsync();
        await Caller.SetUpAsync(owner, TestLlmModels.Fast);

        await Caller.SendAsAsync(owner, new UpdateLlmSettingsCommand([], null));

        (await _records.EnabledLlmModelsOfAsync(owner.ActiveTenantId)).Should().BeEmpty();
        (await _records.DefaultLlmModelOfAsync(owner.ActiveTenantId)).Should().Equal((string?)null);
    }

    [Fact]
    public async Task Records_only_the_change_of_the_default_model_when_the_enabled_models_stay_the_same()
    {
        var owner = await postgres.CreateTenantAsync();
        await Caller.SetUpAsync(owner);
        await Caller.SendAsAsync(owner, new UpdateLlmSettingsCommand([TestLlmModels.Fast, TestLlmModels.Advanced], TestLlmModels.Fast));

        await Caller.SendAsAsync(owner, new UpdateLlmSettingsCommand([TestLlmModels.Advanced, TestLlmModels.Fast], TestLlmModels.Advanced));

        (await _records.AuditEventsOfAsync(owner.ActiveTenantId)).Select(auditEvent => auditEvent.Action)
            .Should().EndWith([AuditAction.EnabledLlmModelsChanged, AuditAction.DefaultLlmModelChanged, AuditAction.DefaultLlmModelChanged]);
    }

    [Fact]
    public async Task Records_nothing_when_nothing_changes()
    {
        var owner = await postgres.CreateTenantAsync();
        await Caller.SetUpAsync(owner, TestLlmModels.Fast);
        var eventCount = (await _records.AuditEventsOfAsync(owner.ActiveTenantId)).Count;

        await Caller.SendAsAsync(owner, new UpdateLlmSettingsCommand([TestLlmModels.Fast], TestLlmModels.Fast));

        (await _records.AuditEventsOfAsync(owner.ActiveTenantId)).Should().HaveCount(eventCount);
    }

    [Fact]
    public async Task Keeps_the_enabled_models_of_a_provider_whose_key_was_removed()
    {
        var owner = await postgres.CreateTenantAsync();
        await Caller.SetUpAsync(owner);
        await Caller.SendAsAsync(owner, new SetLlmProviderKeyCommand(LlmProvider.OpenAI, LlmCaller.ApiKey, PaidTierConfirmed: false));
        await Caller.SendAsAsync(owner, new UpdateLlmSettingsCommand([TestLlmModels.Fast, TestLlmModels.OpenAI], TestLlmModels.Fast));
        await Caller.SendAsAsync(owner, new RemoveLlmProviderKeyCommand(LlmProvider.OpenAI));

        await Caller.SendAsAsync(owner, new UpdateLlmSettingsCommand([TestLlmModels.Advanced], TestLlmModels.Advanced));

        (await _records.EnabledLlmModelsOfAsync(owner.ActiveTenantId)).Should().Equal(TestLlmModels.Advanced, TestLlmModels.OpenAI);
    }

    [Fact]
    public async Task Lets_an_administrator_change_the_models()
    {
        var owner = await postgres.CreateTenantAsync();
        await Caller.SetUpAsync(owner);
        var admin = await postgres.CreateMemberAsync(owner, TenantRole.Admin);

        var result = await Caller.SendAsAsync(admin, new UpdateLlmSettingsCommand([TestLlmModels.Fast], TestLlmModels.Fast));

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Fails_on_the_enabled_models_field_when_a_model_is_not_in_the_catalog()
    {
        var owner = await postgres.CreateTenantAsync();
        await Caller.SetUpAsync(owner);

        var result = await Caller.SendAsAsync(owner, new UpdateLlmSettingsCommand(["unknown-model"], "unknown-model"));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(UpdateLlmSettingsCommand.EnabledModelIds), LlmErrors.ModelUnavailableCode));
    }

    [Fact]
    public async Task Fails_on_the_enabled_models_field_when_the_provider_of_a_model_has_no_key()
    {
        var owner = await postgres.CreateTenantAsync();
        await Caller.SetUpAsync(owner);

        var result = await Caller.SendAsAsync(owner, new UpdateLlmSettingsCommand([TestLlmModels.OpenAI], TestLlmModels.OpenAI));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(UpdateLlmSettingsCommand.EnabledModelIds), LlmErrors.ModelUnavailableCode));
    }

    [Fact]
    public async Task Fails_with_the_invalid_field_when_a_model_id_is_empty()
    {
        var owner = await postgres.CreateTenantAsync();

        var result = await Caller.SendAsAsync(owner, new UpdateLlmSettingsCommand([string.Empty], null));

        result.Error.Fields.Should().Contain(
            new FieldError($"{nameof(UpdateLlmSettingsCommand.EnabledModelIds)}[0]", LlmErrors.ModelUnavailableCode));
    }

    [Fact]
    public async Task Fails_with_the_invalid_field_when_a_model_id_is_too_long()
    {
        var owner = await postgres.CreateTenantAsync();
        var modelId = new string('m', Tenant.LlmModelIdMaxLength + 1);

        var result = await Caller.SendAsAsync(owner, new UpdateLlmSettingsCommand([modelId], modelId));

        result.Error.Fields.Should().Contain(
            new FieldError($"{nameof(UpdateLlmSettingsCommand.EnabledModelIds)}[0]", LlmErrors.ModelUnavailableCode));
    }

    [Fact]
    public async Task Fails_on_the_default_model_field_when_models_are_enabled_without_a_default()
    {
        var owner = await postgres.CreateTenantAsync();
        await Caller.SetUpAsync(owner);

        var result = await Caller.SendAsAsync(owner, new UpdateLlmSettingsCommand([TestLlmModels.Fast], null));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(UpdateLlmSettingsCommand.DefaultModelId), LlmErrors.DefaultModelRequiredCode));
    }

    [Fact]
    public async Task Fails_on_the_default_model_field_when_the_default_model_is_not_enabled()
    {
        var owner = await postgres.CreateTenantAsync();
        await Caller.SetUpAsync(owner);

        var result = await Caller.SendAsAsync(owner, new UpdateLlmSettingsCommand([TestLlmModels.Fast], TestLlmModels.Advanced));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(UpdateLlmSettingsCommand.DefaultModelId), LlmErrors.DefaultModelNotEnabledCode));
    }

    [Fact]
    public async Task Fails_when_the_caller_is_a_member_of_the_tenant()
    {
        var owner = await postgres.CreateTenantAsync();
        var member = await postgres.CreateMemberAsync(owner);

        var result = await Caller.SendAsAsync(member, new UpdateLlmSettingsCommand([], null));

        result.Error.Should().Be(LlmErrors.SettingsForbidden);
    }

    [Fact]
    public async Task Fails_when_the_caller_is_anonymous()
    {
        var result = await _host.SendAsync(new UpdateLlmSettingsCommand([], null));

        result.Error.Should().Be(AccountErrors.SessionInvalid);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();
}
