using AwesomeAssertions;
using Backend.Application.Common.Paging;
using Backend.Application.Llm.SearchLlmModels;
using Backend.Application.Llm.UpdateLlmSettings;
using Backend.Domain.Common;
using Backend.Domain.Llm;
using Backend.Domain.Tenants;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Llm.SearchLlmModels;

public sealed class SearchLlmModelsHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(postgres);

    private LlmCaller Caller => new(_host);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task Returns_the_usable_models_by_category_marking_the_default_to_a_member()
    {
        var owner = await postgres.CreateTenantAsync();
        await Caller.SetUpAsync(owner);
        await Caller.SendAsAsync(owner, new UpdateLlmSettingsCommand([TestLlmModels.Advanced, TestLlmModels.Fast], TestLlmModels.Advanced));
        var member = await postgres.CreateMemberAsync(owner);

        var result = await Caller.SendAsAsync(member, new SearchLlmModelsQuery(new PageRequest(0, 10)));

        result.Value.Should().BeEquivalentTo(new PagedResult<UsableLlmModelDto>(
            [
                new UsableLlmModelDto(TestLlmModels.Fast, LlmProvider.Anthropic, "Test Fast", LlmModelCategory.Fast, IsDefault: false),
                new UsableLlmModelDto(TestLlmModels.Advanced, LlmProvider.Anthropic, "Test Advanced", LlmModelCategory.Advanced, IsDefault: true),
            ],
            TotalCount: 2,
            Offset: 0,
            Limit: 10));
    }

    [Fact]
    public async Task Returns_to_a_restricted_member_only_the_models_they_can_use_with_their_own_default()
    {
        var owner = await postgres.CreateTenantAsync();
        await Caller.SetUpAsync(owner);
        await Caller.SendAsAsync(owner, new UpdateLlmSettingsCommand([TestLlmModels.Advanced, TestLlmModels.Fast], TestLlmModels.Advanced));
        var member = await postgres.CreateMemberAsync(owner);
        await postgres.SetMemberLlmAccessAsync(owner, member.Id, access => access.ChangeModels(false, [], [LlmModelCategory.Fast], []));

        var result = await Caller.SendAsAsync(member, new SearchLlmModelsQuery(new PageRequest(0, 10)));

        result.Value.Items.Should().BeEquivalentTo(
            [new UsableLlmModelDto(TestLlmModels.Fast, LlmProvider.Anthropic, "Test Fast", LlmModelCategory.Fast, IsDefault: true)]);
    }

    [Fact]
    public async Task Returns_a_single_model_allowed_to_a_member()
    {
        var owner = await postgres.CreateTenantAsync();
        await Caller.SetUpAsync(owner);
        await Caller.SendAsAsync(owner, new UpdateLlmSettingsCommand([TestLlmModels.Advanced, TestLlmModels.Fast], TestLlmModels.Fast));
        var member = await postgres.CreateMemberAsync(owner, TenantRole.Admin);
        await postgres.SetMemberLlmAccessAsync(owner, member.Id, access => access.ChangeModels(false, [], [], [TestLlmModels.Advanced]));

        var result = await Caller.SendAsAsync(member, new SearchLlmModelsQuery(new PageRequest(0, 10)));

        result.Value.Items.Select(model => (model.Id, model.IsDefault)).Should().Equal((TestLlmModels.Advanced, true));
    }

    [Fact]
    public async Task Ignores_the_restrictions_of_the_owner()
    {
        var owner = await postgres.CreateTenantAsync();
        await Caller.SetUpAsync(owner);
        await Caller.SendAsAsync(owner, new UpdateLlmSettingsCommand([TestLlmModels.Advanced, TestLlmModels.Fast], TestLlmModels.Fast));
        await postgres.SetMemberLlmAccessAsync(owner, owner.Id, access => access.ChangeModels(false, [], [], []));

        var result = await Caller.SendAsAsync(owner, new SearchLlmModelsQuery(new PageRequest(0, 10)));

        result.Value.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task Returns_only_the_enabled_models()
    {
        var owner = await postgres.CreateTenantAsync();
        await Caller.SetUpAsync(owner, TestLlmModels.Fast);

        var result = await Caller.SendAsAsync(owner, new SearchLlmModelsQuery(new PageRequest(0, 10)));

        result.Value.Items.Select(model => model.Id).Should().Equal(TestLlmModels.Fast);
    }

    [Fact]
    public async Task Returns_no_model_when_the_tenant_has_no_key()
    {
        var owner = await postgres.CreateTenantAsync();

        var result = await Caller.SendAsAsync(owner, new SearchLlmModelsQuery(new PageRequest(0, 10)));

        result.Value.TotalCount.Should().Be(0);
    }

    [Fact]
    public async Task Returns_one_page_of_the_models_by_display_name()
    {
        var owner = await postgres.CreateTenantAsync();
        await Caller.SetUpAsync(owner);
        await Caller.SendAsAsync(owner, new UpdateLlmSettingsCommand([TestLlmModels.Fast, TestLlmModels.Advanced], TestLlmModels.Fast));

        var result = await Caller.SendAsAsync(owner, new SearchLlmModelsQuery(new PageRequest(1, 1), LlmModelSort.DisplayNameAsc));

        result.Value.Items.Select(model => model.Id).Should().Equal(TestLlmModels.Fast);
        result.Value.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task Fails_when_the_sort_is_unknown()
    {
        var owner = await postgres.CreateTenantAsync();

        var result = await Caller.SendAsAsync(owner, new SearchLlmModelsQuery(new PageRequest(0, 10), (LlmModelSort)99));

        result.Error.Fields.Should().Equal(new FieldError(nameof(SearchLlmModelsQuery.Sort), CommonErrors.SortInvalidCode));
    }
}
