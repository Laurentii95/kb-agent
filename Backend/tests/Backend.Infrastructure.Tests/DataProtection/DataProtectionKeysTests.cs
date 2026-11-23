using AwesomeAssertions;
using Backend.Application.Common.Abstractions;
using Backend.Infrastructure.DataProtection;
using Backend.Infrastructure.Persistence;
using Backend.Testing;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Npgsql;
using Xunit;

namespace Backend.Infrastructure.Tests.DataProtection;

public sealed class DataProtectionKeysTests(PostgresFixture fixture)
{
    private const string Purpose = "tests";
    private const string Secret = "canary-7d1f3a";

    [Fact]
    public async Task Stores_the_keys_in_the_database_encrypted_with_the_certificate()
    {
        var database = await fixture.CreateDatabaseAsync();
        using var host = await StartAsync(database, TestCertificate.Create());

        Protect(host, Secret);

        var keys = await ReadKeysAsync(database);
        keys.Should().ContainSingle().Which.Should().Contain("<EncryptedData").And.NotContain("<masterKey");
    }

    [Fact]
    public async Task Unprotects_data_protected_by_another_process_with_the_same_certificate()
    {
        var database = await fixture.CreateDatabaseAsync();
        var certificate = TestCertificate.Create();
        string protectedSecret;
        using (var first = await StartAsync(database, certificate))
        {
            protectedSecret = Protect(first, Secret);
        }

        using var second = await StartAsync(database, certificate);

        Unprotect(second, protectedSecret).Should().Be(Secret);
    }

    [Fact]
    public async Task Unprotects_data_protected_with_the_previous_certificate_during_a_rotation()
    {
        var database = await fixture.CreateDatabaseAsync();
        var previous = TestCertificate.Create();
        string protectedSecret;
        using (var beforeRotation = await StartAsync(database, previous))
        {
            protectedSecret = Protect(beforeRotation, Secret);
        }

        using var afterRotation = await StartAsync(database, TestCertificate.Create(), previous);

        Unprotect(afterRotation, protectedSecret).Should().Be(Secret);
    }

    [Fact]
    public async Task Fails_to_start_without_a_certificate()
    {
        var database = await fixture.CreateDatabaseAsync();

        var start = () => StartAsync(database, certificate: null);

        await start.Should().ThrowAsync<OptionsValidationException>();
    }

    private static string Protect(IHost host, string plaintext) =>
        host.Services.GetRequiredService<IDataProtectionProvider>().CreateProtector(Purpose).Protect(plaintext);

    private static string Unprotect(IHost host, string protectedText) =>
        host.Services.GetRequiredService<IDataProtectionProvider>().CreateProtector(Purpose).Unprotect(protectedText);

    private static async Task<IHost> StartAsync(
        string connectionString, TestCertificate? certificate, TestCertificate? previous = null)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = connectionString,
            ["DataProtection:CertificatePem"] = certificate?.CertificatePem,
            ["DataProtection:PrivateKeyPem"] = certificate?.PrivateKeyPem,
            ["DataProtection:PreviousCertificatePem"] = previous?.CertificatePem,
            ["DataProtection:PreviousPrivateKeyPem"] = previous?.PrivateKeyPem,
        });
        builder.Services.AddScoped<ICurrentUser>(_ => new TestUser());
        builder.Services.AddPersistence();
        builder.AddDataProtectionKeys();

        var host = builder.Build();
        await host.StartAsync(TestContext.Current.CancellationToken);
        return host;
    }

    private static async Task<List<string>> ReadKeysAsync(string connectionString)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand("SELECT xml FROM data_protection_keys", connection);
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        var keys = new List<string>();
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            keys.Add(reader.GetString(0));
        }

        return keys;
    }
}
