using AwesomeAssertions;
using Backend.Application.Llm.GetMemberLlmAccess;
using Backend.Application.Llm.UpdateMemberLlmAccess;
using Backend.Application.Tests.Members;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Llm;
using Backend.Domain.Tenants;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Llm.UpdateMemberLlmAccess;

public sealed class UpdateMemberLlmAccessHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    private MemberScenarios Members => new(_host, postgres, _records);

    [Fact]
    public async Task Saves_the_access_and_the_limit_and_records_both_changes()
    {
        var owner = await Members.CreateTenantAsync();
        var admin = await Members.AddMemberAsync(owner, TenantRole.Admin);
        var member = await Members.AddMemberAsync(owner);

        var result = await Members.SendAsAsync(admin, Restricted(member, limitUsd: 20m));

        result.IsSuccess.Should().BeTrue();
        (await Members.SendAsAsync(owner, new GetMemberLlmAccessQuery(member.MembershipId))).Value.Should().BeEquivalentTo(new
        {
            AllModels = false,
            Categories = new[] { LlmModelCategory.Fast },
            MonthlyLimitUsd = 20m,
        });
        (await _records.AuditEventsOfAsync(owner.TenantId)).Select(auditEvent => auditEvent.Action).Should().EndWith(
            [AuditAction.MemberLlmAccessChanged, AuditAction.MemberUsageLimitChanged]);
    }

    [Fact]
    public async Task Clears_the_selections_when_every_model_is_allowed()
    {
        var owner = await Members.CreateTenantAsync();
        var member = await Members.AddMemberAsync(owner);
        await Members.SendAsAsync(owner, Restricted(member, limitUsd: null));

        await Members.SendAsAsync(owner, new UpdateMemberLlmAccessCommand(
            member.MembershipId, AllModels: true, [LlmProvider.OpenAI], [LlmModelCategory.Fast], [], null));

        (await Members.SendAsAsync(owner, new GetMemberLlmAccessQuery(member.MembershipId))).Value.Should().BeEquivalentTo(new
        {
            AllModels = true,
            Providers = Array.Empty<LlmProvider>(),
            Categories = Array.Empty<LlmModelCategory>(),
        });
    }

    [Fact]
    public async Task Records_nothing_when_nothing_changes()
    {
        var owner = await Members.CreateTenantAsync();
        var member = await Members.AddMemberAsync(owner);
        await Members.SendAsAsync(owner, Restricted(member, limitUsd: 5m));
        var eventCount = (await _records.AuditEventsOfAsync(owner.TenantId)).Count;

        var result = await Members.SendAsAsync(owner, Restricted(member, limitUsd: 5.00m));

        result.IsSuccess.Should().BeTrue();
        (await _records.AuditEventsOfAsync(owner.TenantId)).Should().HaveCount(eventCount);
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("1000000.01")]
    [InlineData("1.234")]
    public async Task Fails_on_the_limit_field_when_the_limit_is_not_a_valid_amount(string limit)
    {
        var owner = await Members.CreateTenantAsync();
        var member = await Members.AddMemberAsync(owner);

        var result = await Members.SendAsAsync(
            owner, Restricted(member, decimal.Parse(limit, System.Globalization.CultureInfo.InvariantCulture)));

        result.Error.Fields.Select(field => (field.Field, field.Code)).Should().Equal(
            (nameof(UpdateMemberLlmAccessCommand.MonthlyLimitUsd), LlmErrors.UsageLimitInvalidCode));
    }

    [Fact]
    public async Task Fails_when_a_category_or_a_provider_is_unknown()
    {
        var owner = await Members.CreateTenantAsync();
        var member = await Members.AddMemberAsync(owner);

        var result = await Members.SendAsAsync(owner, new UpdateMemberLlmAccessCommand(
            member.MembershipId, AllModels: false, [(LlmProvider)99], [(LlmModelCategory)99], [""], null));

        result.Error.Fields.Select(field => field.Code).Should().BeEquivalentTo(
            [LlmErrors.ProviderInvalidCode, LlmErrors.CategoryInvalidCode, LlmErrors.ModelUnavailableCode]);
    }

    [Fact]
    public async Task Fails_when_the_member_is_the_owner()
    {
        var owner = await Members.CreateTenantAsync();
        var admin = await Members.AddMemberAsync(owner, TenantRole.Admin);

        var result = await Members.SendAsAsync(admin, Restricted(owner, limitUsd: null));

        result.Error.Should().Be(MembershipErrors.OwnerUnchangeable);
    }

    [Fact]
    public async Task Fails_when_the_member_is_the_caller()
    {
        var owner = await Members.CreateTenantAsync();
        var admin = await Members.AddMemberAsync(owner, TenantRole.Admin);

        var result = await Members.SendAsAsync(admin, Restricted(admin, limitUsd: null));

        result.Error.Should().Be(MembershipErrors.OwnMembership);
    }

    [Fact]
    public async Task Fails_when_the_membership_belongs_to_another_tenant()
    {
        var other = await Members.CreateTenantAsync();
        var stranger = await Members.AddMemberAsync(other);
        var owner = await Members.CreateTenantAsync();

        var result = await Members.SendAsAsync(owner, Restricted(stranger, limitUsd: null));

        result.Error.Should().Be(MembershipErrors.NotFound);
    }

    [Fact]
    public async Task Fails_when_the_caller_is_a_member()
    {
        var owner = await Members.CreateTenantAsync();
        var member = await Members.AddMemberAsync(owner);
        var other = await Members.AddMemberAsync(owner);

        var result = await Members.SendAsAsync(member, Restricted(other, limitUsd: null));

        result.Error.Should().Be(MembershipErrors.ManageForbidden);
    }

    [Fact]
    public async Task Fails_when_the_caller_is_anonymous()
    {
        var result = await _host.SendAsync(new UpdateMemberLlmAccessCommand(Guid.CreateVersion7(), true, [], [], [], null));

        result.Error.Should().Be(AccountErrors.SessionInvalid);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    private static UpdateMemberLlmAccessCommand Restricted(TenantUser member, decimal? limitUsd) =>
        new(member.MembershipId, AllModels: false, [], [LlmModelCategory.Fast], [], limitUsd);
}
