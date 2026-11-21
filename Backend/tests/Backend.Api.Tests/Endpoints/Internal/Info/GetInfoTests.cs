using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Backend.Api.Endpoints.Internal.Info;
using Backend.Application.Common.Abstractions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Backend.Api.Tests.Endpoints.Internal.Info;

public sealed class GetInfoTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Returns_the_version_of_the_running_build_when_called_anonymously()
    {
        using var client = factory.CreateClient();
        var appVersion = factory.Services.GetRequiredService<IAppVersion>();

        using var response = await client.GetAsync("/api/internal/info", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetInfo.Response>(TestContext.Current.CancellationToken);
        body.Should().BeEquivalentTo(new GetInfo.Response(appVersion.Version));
        appVersion.Version.Should().MatchRegex(@"^\d+\.\d+\.\d+\+[0-9a-f]{40}$");
    }
}
