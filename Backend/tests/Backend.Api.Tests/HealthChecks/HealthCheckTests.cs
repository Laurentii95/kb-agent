using System.Net;
using AwesomeAssertions;
using Backend.Testing;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Backend.Api.Tests.HealthChecks;

public sealed class HealthCheckTests(WebApplicationFactory<Program> factory, PostgresFixture postgres)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string LivePath = "/health/live";
    private const string ReadyPath = "/health/ready";
    private const string DefaultConnectionString = "ConnectionStrings:Default";
    private const string UnreachableDatabase = "Host=127.0.0.1;Port=1;Database=kbagent;Username=application;Password=application;Timeout=1";

    [Theory]
    [InlineData(LivePath)]
    [InlineData(ReadyPath)]
    public async Task Returns_healthy_when_the_database_is_reachable(string path)
    {
        var (status, body) = await GetAsync(postgres.ApplicationConnectionString, path);

        status.Should().Be(HttpStatusCode.OK);
        body.Should().Be("Healthy");
    }

    [Fact]
    public async Task Returns_unhealthy_readiness_when_the_database_is_unreachable()
    {
        var (status, body) = await GetAsync(UnreachableDatabase, ReadyPath);

        status.Should().Be(HttpStatusCode.ServiceUnavailable);
        body.Should().Be("Unhealthy");
    }

    [Fact]
    public async Task Returns_healthy_liveness_when_the_database_is_unreachable()
    {
        var (status, body) = await GetAsync(UnreachableDatabase, LivePath);

        status.Should().Be(HttpStatusCode.OK);
        body.Should().Be("Healthy");
    }

    private async Task<(HttpStatusCode Status, string Body)> GetAsync(string connectionString, string path)
    {
        using var client = factory
            .WithWebHostBuilder(builder => builder.UseSetting(DefaultConnectionString, connectionString))
            .CreateClient();

        using var response = await client.GetAsync(path, TestContext.Current.CancellationToken);

        return (response.StatusCode, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }
}
