using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using Backend.Domain.Tenants;
using Backend.Testing;
using Xunit;

namespace Backend.Api.Tests.Endpoints.Internal.MemberLlmAccess;

public sealed class MemberLlmAccessEndpointsTests(ApiFactory factory, PostgresFixture postgres) : IClassFixture<ApiFactory>
{
    private const string AccessPath = "/api/internal/admin/member-llm-access";

    private readonly DatabaseRecords _records = new(postgres);

    [Fact]
    public async Task Answers_unauthorized_when_the_caller_is_anonymous()
    {
        using var client = await AntiforgeryClient.CreateAsync(factory);

        using var response = await client.GetAsync($"{AccessPath}/{Guid.CreateVersion7()}", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Answers_not_found_when_the_member_does_not_exist()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);

        using var response = await client.GetAsync($"{AccessPath}/{Guid.CreateVersion7()}", TestContext.Current.CancellationToken);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        problem.GetProperty("code").GetString().Should().Be(MembershipErrors.NotFound.Code);
    }

    [Fact]
    public async Task Answers_a_validation_problem_when_the_limit_is_negative()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);

        using var response = await client.PutAsJsonAsync(
            $"{AccessPath}/{Guid.CreateVersion7()}",
            new { allModels = true, providers = Array.Empty<string>(), categories = Array.Empty<string>(), modelIds = Array.Empty<string>(), monthlyLimitUsd = -1 },
            TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Forbids_a_member()
    {
        using var client = await SignedInClient.CreateAsync(
            factory, _records, userId => postgres.ChangeRoleAsync(userId, TenantRole.Member));

        using var response = await client.GetAsync($"{AccessPath}/{Guid.CreateVersion7()}", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
