using Backend.Application.Common.Abstractions;
using Backend.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Backend.Api.Tests;

/// <summary>
/// The API host of the tests, called over HTTPS like behind the gateway, connected to the shared test database with its
/// own Data Protection certificate, to the shared test bucket and to the shared Valkey server; LLM providers and the
/// embedding server are never called.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly PostgresFixture _postgres;

    private readonly SeaweedFsFixture _seaweedFs;

    private readonly ValkeyFixture _valkey;

    private readonly TestCertificate _certificate = TestCertificate.Create();

    /// <summary>The LLM client of the host, which verifies keys and answers with scripted replies, without calling any provider.</summary>
    public FakeLlmClient LlmClient { get; } = new();

    public ApiFactory(PostgresFixture postgres, SeaweedFsFixture seaweedFs, ValkeyFixture valkey)
    {
        _postgres = postgres;
        _seaweedFs = seaweedFs;
        _valkey = valkey;
        ClientOptions.BaseAddress = new Uri("https://localhost");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", _postgres.ApplicationConnectionString);
        builder.UseSetting("DataProtection:CertificatePem", _certificate.CertificatePem);
        builder.UseSetting("DataProtection:PrivateKeyPem", _certificate.PrivateKeyPem);
        _seaweedFs.ConfigureHost(builder);
        _valkey.ConfigureHost(builder);
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<ILlmClient>(LlmClient);
            services.AddSingleton<IEmbeddingProvider>(new FakeEmbeddingProvider());
        });
    }
}
