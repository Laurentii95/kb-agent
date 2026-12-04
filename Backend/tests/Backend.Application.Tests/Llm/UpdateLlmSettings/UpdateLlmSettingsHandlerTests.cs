using AwesomeAssertions;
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
    public async Task Saves_the_default_model_and_records_the_change()
    {
        var owner = await postgres.CreateTenantAsync();
        await Caller.SetUpAsync(owner);

        var result = await Caller.SendAsAsync(owner, new UpdateLlmSettingsCommand(TestLlmModels.Advanced));

        result.IsSuccess.Should().BeTrue();
        (await _records.DefaultLlmModelOfAsync(owner.ActiveTenantId)).Should().Equal(TestLlmModels.Advanced);
        (await _records.AuditEventsOfAsync(owner.ActiveTenantId)).Select(auditEvent => auditEvent.Action)
            .Should().EndWith(AuditAction.DefaultLlmModelChanged);
    }

    [Fact]
    public async Task Unsets_the_default_model()
    {
        var owner = await postgres.CreateTenantAsync();
        await Caller.SetUpAsync(owner, TestLlmModels.Fast);

        await Caller.SendAsAsync(owner, new UpdateLlmSettingsCommand(null));

        (await _records.DefaultLlmModelOfAsync(owner.ActiveTenantId)).Should().Equal((string?)null);
    }

    [Fact]
    public async Task Records_nothing_when_the_default_model_does_not_change()
    {
        var owner = await postgres.CreateTenantAsync();
        await Caller.SetUpAsync(owner, TestLlmModels.Fast);
        var eventCount = (await _records.AuditEventsOfAsync(owner.ActiveTenantId)).Count;

        await Caller.SendAsAsync(owner, new UpdateLlmSettingsCommand(TestLlmModels.Fast));

        (await _records.AuditEventsOfAsync(owner.ActiveTenantId)).Should().HaveCount(eventCount);
    }

    [Fact]
    public async Task Lets_an_administrator_change_the_default_model()
    {
        var owner = await postgres.CreateTenantAsync();
        await Caller.SetUpAsync(owner);
        var admin = await postgres.CreateMemberAsync(owner, TenantRole.Admin);

        var result = await Caller.SendAsAsync(admin, new UpdateLlmSettingsCommand(TestLlmModels.Fast));

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Fails_on_the_model_field_when_the_model_is_not_in_the_catalog()
    {
        var owner = await postgres.CreateTenantAsync();
        await Caller.SetUpAsync(owner);

        var result = await Caller.SendAsAsync(owner, new UpdateLlmSettingsCommand("unknown-model"));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(UpdateLlmSettingsCommand.DefaultModelId), LlmErrors.ModelUnavailableCode));
    }

    [Fact]
    public async Task Fails_on_the_model_field_when_its_provider_has_no_key()
    {
        var owner = await postgres.CreateTenantAsync();

        var result = await Caller.SendAsAsync(owner, new UpdateLlmSettingsCommand(TestLlmModels.Fast));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(UpdateLlmSettingsCommand.DefaultModelId), LlmErrors.ModelUnavailableCode));
    }

    [Fact]
    public async Task Fails_with_the_invalid_field_when_the_model_id_is_empty()
    {
        var owner = await postgres.CreateTenantAsync();

        var result = await Caller.SendAsAsync(owner, new UpdateLlmSettingsCommand(string.Empty));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(UpdateLlmSettingsCommand.DefaultModelId), LlmErrors.ModelUnavailableCode));
    }

    [Fact]
    public async Task Fails_with_the_invalid_field_when_the_model_id_is_too_long()
    {
        var owner = await postgres.CreateTenantAsync();

        var result = await Caller.SendAsAsync(
            owner, new UpdateLlmSettingsCommand(new string('m', Tenant.LlmModelIdMaxLength + 1)));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(UpdateLlmSettingsCommand.DefaultModelId), LlmErrors.ModelUnavailableCode));
    }

    [Fact]
    public async Task Fails_when_the_caller_is_a_member_of_the_tenant()
    {
        var owner = await postgres.CreateTenantAsync();
        var member = await postgres.CreateMemberAsync(owner);

        var result = await Caller.SendAsAsync(member, new UpdateLlmSettingsCommand(null));

        result.Error.Should().Be(LlmErrors.SettingsForbidden);
    }

    [Fact]
    public async Task Fails_when_the_caller_is_anonymous()
    {
        var result = await _host.SendAsync(new UpdateLlmSettingsCommand(null));

        result.Error.Should().Be(AccountErrors.SessionInvalid);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();
}
