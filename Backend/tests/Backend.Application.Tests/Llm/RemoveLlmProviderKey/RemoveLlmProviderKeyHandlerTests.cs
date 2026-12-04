using AwesomeAssertions;
using Backend.Application.Llm.RemoveLlmProviderKey;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using Backend.Domain.Llm;
using Backend.Domain.Tenants;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Llm.RemoveLlmProviderKey;

public sealed class RemoveLlmProviderKeyHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    private LlmCaller Caller => new(_host);

    [Fact]
    public async Task Deletes_the_key_and_records_its_removal()
    {
        var owner = await postgres.CreateTenantAsync();
        await Caller.SetUpAsync(owner);

        var result = await Caller.SendAsAsync(owner, new RemoveLlmProviderKeyCommand(LlmProvider.Anthropic));

        result.IsSuccess.Should().BeTrue();
        (await _records.LlmKeysOfAsync(owner.ActiveTenantId)).Should().BeEmpty();
        (await _records.AuditEventsOfAsync(owner.ActiveTenantId)).Select(auditEvent => auditEvent.Action)
            .Should().EndWith(AuditAction.LlmProviderKeyRemoved);
    }

    [Fact]
    public async Task Unsets_a_default_model_of_the_provider_and_records_the_change()
    {
        var owner = await postgres.CreateTenantAsync();
        await Caller.SetUpAsync(owner, TestLlmModels.Fast);

        await Caller.SendAsAsync(owner, new RemoveLlmProviderKeyCommand(LlmProvider.Anthropic));

        (await _records.DefaultLlmModelOfAsync(owner.ActiveTenantId)).Should().Equal((string?)null);
        (await _records.AuditEventsOfAsync(owner.ActiveTenantId)).Select(auditEvent => auditEvent.Action)
            .Should().EndWith([AuditAction.LlmProviderKeyRemoved, AuditAction.DefaultLlmModelChanged]);
    }

    [Fact]
    public async Task Fails_when_the_tenant_has_no_key_of_the_provider()
    {
        var owner = await postgres.CreateTenantAsync();

        var result = await Caller.SendAsAsync(owner, new RemoveLlmProviderKeyCommand(LlmProvider.Anthropic));

        result.Error.Should().Be(LlmErrors.KeyNotFound);
    }

    [Fact]
    public async Task Fails_when_only_another_tenant_has_a_key()
    {
        var other = await postgres.CreateTenantAsync();
        await Caller.SetUpAsync(other);
        var owner = await postgres.CreateTenantAsync();

        var result = await Caller.SendAsAsync(owner, new RemoveLlmProviderKeyCommand(LlmProvider.Anthropic));

        result.Error.Should().Be(LlmErrors.KeyNotFound);
        (await _records.LlmKeysOfAsync(other.ActiveTenantId)).Should().ContainSingle();
    }

    [Fact]
    public async Task Fails_and_keeps_the_key_when_the_caller_is_an_administrator()
    {
        var owner = await postgres.CreateTenantAsync();
        await Caller.SetUpAsync(owner);
        var admin = await postgres.CreateMemberAsync(owner, TenantRole.Admin);

        var result = await Caller.SendAsAsync(admin, new RemoveLlmProviderKeyCommand(LlmProvider.Anthropic));

        result.Error.Should().Be(LlmErrors.KeysForbidden);
        (await _records.LlmKeysOfAsync(owner.ActiveTenantId)).Should().ContainSingle();
    }

    [Fact]
    public async Task Fails_with_the_invalid_field_when_the_provider_is_not_supported()
    {
        var owner = await postgres.CreateTenantAsync();
        const LlmProvider Unsupported = (LlmProvider)99;

        var result = await Caller.SendAsAsync(owner, new RemoveLlmProviderKeyCommand(Unsupported));

        result.Error.Fields.Should().Equal(new FieldError(nameof(RemoveLlmProviderKeyCommand.Provider), LlmErrors.ProviderInvalidCode));
    }

    [Fact]
    public async Task Fails_when_the_caller_is_anonymous()
    {
        var result = await _host.SendAsync(new RemoveLlmProviderKeyCommand(LlmProvider.Anthropic));

        result.Error.Should().Be(AccountErrors.SessionInvalid);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();
}
