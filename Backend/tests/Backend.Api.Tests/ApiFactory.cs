using Backend.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Backend.Api.Tests;

/// <summary>
/// The API host of the tests, called over HTTPS like behind the gateway, connected to the shared test database with its
/// own Data Protection certificate and to the shared test bucket.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly PostgresFixture _postgres;

    private readonly SeaweedFsFixture _seaweedFs;

    private readonly TestCertificate _certificate = TestCertificate.Create();

    public ApiFactory(PostgresFixture postgres, SeaweedFsFixture seaweedFs)
    {
        _postgres = postgres;
        _seaweedFs = seaweedFs;
        ClientOptions.BaseAddress = new Uri("https://localhost");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", _postgres.ApplicationConnectionString);
        builder.UseSetting("DataProtection:CertificatePem", _certificate.CertificatePem);
        builder.UseSetting("DataProtection:PrivateKeyPem", _certificate.PrivateKeyPem);
        _seaweedFs.ConfigureHost(builder);
    }
}
