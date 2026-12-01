using System.Globalization;
using Backend.Application.Common.Abstractions;
using Backend.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Backend.Worker.Tests;

/// <summary>The worker host of the tests, running jobs from its own empty database, sending emails to Mailpit, storing files in the shared test bucket, notifying through the shared Valkey server and computing fake embeddings.</summary>
public sealed class WorkerFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    /// <summary>The number of attempts after which a failing job is marked failed.</summary>
    public const int MaxAttempts = 2;

    private readonly PostgresFixture _postgres;

    private readonly MailpitFixture _mailpit;

    private readonly SeaweedFsFixture _seaweedFs;

    private readonly ValkeyFixture _valkey;

    public WorkerFactory(PostgresFixture postgres, MailpitFixture mailpit, SeaweedFsFixture seaweedFs, ValkeyFixture valkey)
    {
        _postgres = postgres;
        _mailpit = mailpit;
        _seaweedFs = seaweedFs;
        _valkey = valkey;
    }

    /// <summary>The embeddings the worker computes, which tests can make unavailable.</summary>
    public FakeEmbeddingProvider Embeddings { get; } = new();

    /// <summary>The connection string of the application role to the database of this worker.</summary>
    public string ConnectionString { get; private set; } = string.Empty;

    public async ValueTask InitializeAsync()
    {
        ConnectionString = await _postgres.CreateDatabaseAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", ConnectionString);
        builder.UseSetting("Email:Host", _mailpit.SmtpHost);
        builder.UseSetting("Email:Port", _mailpit.SmtpPort.ToString(CultureInfo.InvariantCulture));
        builder.UseSetting("Email:Security", "None");
        builder.UseSetting("Email:FromAddress", "noreply@kb-agent.test");
        builder.UseSetting("Email:FromName", "kb-agent tests");
        _seaweedFs.ConfigureHost(builder);
        _valkey.ConfigureHost(builder);
        builder.UseSetting("Queue:MaxAttempts", MaxAttempts.ToString(CultureInfo.InvariantCulture));
        builder.UseSetting("Queue:RetryDelay", "00:00:01");
        builder.UseSetting("Queue:PollingInterval", "00:00:00.100");
        builder.ConfigureTestServices(services => services.AddSingleton<IEmbeddingProvider>(Embeddings));
    }
}
