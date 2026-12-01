using Backend.Infrastructure.RealTime;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.AspNetCore.Hosting;
using Xunit;

namespace Backend.Testing;

/// <summary>A Valkey server carrying the real-time messages of the hosts under test, shared by every test of a run.</summary>
public sealed class ValkeyFixture : IAsyncLifetime
{
    private const string Image = "valkey/valkey:9.0.8-alpine";

    private const int ContainerPort = 6379;

    private readonly IContainer _container = new ContainerBuilder(Image)
        .WithPortBinding(ContainerPort, assignRandomHostPort: true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilCommandIsCompleted("valkey-cli", "ping"))
        .Build();

    /// <summary>The connection string of the server; set once the server has started.</summary>
    public string ConnectionString { get; private set; } = default!;

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        ConnectionString = $"{_container.Hostname}:{_container.GetMappedPublicPort(ContainerPort)}";
    }

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();

    /// <summary>Points the backplane of a host under test to the server.</summary>
    /// <param name="builder">The builder of the host under test.</param>
    public void ConfigureHost(IWebHostBuilder builder) =>
        builder.UseSetting($"{BackplaneOptions.SectionName}:{nameof(BackplaneOptions.Valkey)}", ConnectionString);
}
