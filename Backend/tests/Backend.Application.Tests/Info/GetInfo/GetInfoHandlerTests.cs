using AwesomeAssertions;
using Backend.Application.Common.Abstractions;
using Backend.Application.Info.GetInfo;
using Xunit;

namespace Backend.Application.Tests.Info.GetInfo;

public sealed class GetInfoHandlerTests
{
    [Fact]
    public async Task Returns_the_version_of_the_running_build_when_handled()
    {
        var handler = new GetInfoHandler(new FixedAppVersion("1.4.0+3f9a2c1"));

        var info = await handler.Handle(new GetInfoQuery(), TestContext.Current.CancellationToken);

        info.Should().BeEquivalentTo(new InfoDto("1.4.0+3f9a2c1"));
    }

    private sealed class FixedAppVersion(string version) : IAppVersion
    {
        public string Version { get; } = version;
    }
}
