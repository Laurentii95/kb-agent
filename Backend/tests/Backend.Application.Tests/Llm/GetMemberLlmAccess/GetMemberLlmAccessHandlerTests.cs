using AwesomeAssertions;
using Backend.Application.Llm.GetLlmSettings;
using Backend.Application.Llm.GetMemberLlmAccess;
using Backend.Application.Llm.SetLlmProviderKey;
using Backend.Application.Llm.UpdateLlmSettings;
using Backend.Application.Llm.UpdateMemberLlmAccess;
using Backend.Application.Tests.Members;
using Backend.Domain.Accounts;
using Backend.Domain.Llm;
using Backend.Domain.Tenants;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Llm.GetMemberLlmAccess;

public sealed class GetMemberLlmAccessHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    private MemberScenarios Members => new(_host, postgres, _records);

    [Fact]
    public async Task Returns_every_model_and_no_limit_to_a_member_without_restrictions()
    {
        var owner = await Members.CreateTenantAsync();
        await Members.SendAsAsync(owner, new SetLlmProviderKeyCommand(LlmProvider.Anthropic, LlmCaller.ApiKey, PaidTierConfirmed: false));
        await Members.SendAsAsync(owner, new UpdateLlmSettingsCommand([TestLlmModels.Fast], TestLlmModels.Fast));
        var member = await Members.AddMemberAsync(owner);

        var result = await Members.SendAsAsync(owner, new GetMemberLlmAccessQuery(member.MembershipId));

        result.Value.Should().BeEquivalentTo(new
        {
            member.MembershipId,
            AllModels = true,
            Providers = Array.Empty<LlmProvider>(),
            Categories = Array.Empty<LlmModelCategory>(),
            ModelIds = Array.Empty<string>(),
            MonthlyLimitUsd = (decimal?)null,
            SpentUsd = 0m,
            Models = new[] { new LlmModelDto(TestLlmModels.Fast, LlmProvider.Anthropic, "Test Fast", LlmModelCategory.Fast) },
        });
    }

    [Fact]
    public async Task Returns_the_saved_access()
    {
        var owner = await Members.CreateTenantAsync();
        var member = await Members.AddMemberAsync(owner);
        await Members.SendAsAsync(owner, new UpdateMemberLlmAccessCommand(
            member.MembershipId, AllModels: false, [LlmProvider.OpenAI], [LlmModelCategory.Fast], [TestLlmModels.Advanced], 12.5m));

        var result = await Members.SendAsAsync(owner, new GetMemberLlmAccessQuery(member.MembershipId));

        result.Value.Should().BeEquivalentTo(new
        {
            AllModels = false,
            Providers = new[] { LlmProvider.OpenAI },
            Categories = new[] { LlmModelCategory.Fast },
            ModelIds = new[] { TestLlmModels.Advanced },
            MonthlyLimitUsd = 12.5m,
        });
    }

    [Fact]
    public async Task Fails_when_the_member_is_the_owner()
    {
        var owner = await Members.CreateTenantAsync();
        var admin = await Members.AddMemberAsync(owner, TenantRole.Admin);

        var result = await Members.SendAsAsync(admin, new GetMemberLlmAccessQuery(owner.MembershipId));

        result.Error.Should().Be(MembershipErrors.OwnerUnchangeable);
    }

    [Fact]
    public async Task Fails_when_the_member_is_the_caller()
    {
        var owner = await Members.CreateTenantAsync();
        var admin = await Members.AddMemberAsync(owner, TenantRole.Admin);

        var result = await Members.SendAsAsync(admin, new GetMemberLlmAccessQuery(admin.MembershipId));

        result.Error.Should().Be(MembershipErrors.OwnMembership);
    }

    [Fact]
    public async Task Fails_when_the_membership_belongs_to_another_tenant()
    {
        var other = await Members.CreateTenantAsync();
        var stranger = await Members.AddMemberAsync(other);
        var owner = await Members.CreateTenantAsync();

        var result = await Members.SendAsAsync(owner, new GetMemberLlmAccessQuery(stranger.MembershipId));

        result.Error.Should().Be(MembershipErrors.NotFound);
    }

    [Fact]
    public async Task Fails_when_the_caller_is_a_member()
    {
        var owner = await Members.CreateTenantAsync();
        var member = await Members.AddMemberAsync(owner);
        var other = await Members.AddMemberAsync(owner);

        var result = await Members.SendAsAsync(member, new GetMemberLlmAccessQuery(other.MembershipId));

        result.Error.Should().Be(MembershipErrors.ManageForbidden);
    }

    [Fact]
    public async Task Fails_when_the_caller_is_anonymous()
    {
        var result = await _host.SendAsync(new GetMemberLlmAccessQuery(Guid.CreateVersion7()));

        result.Error.Should().Be(AccountErrors.SessionInvalid);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();
}
