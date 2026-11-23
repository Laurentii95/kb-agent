using AwesomeAssertions;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.DataProtection.XmlEncryption;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace Backend.Api.Tests.DataProtection;

public sealed class DataProtectionKeysTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public void Encrypts_new_keys_with_the_configured_certificate()
    {
        var keyManagement = factory.Services.GetRequiredService<IOptions<KeyManagementOptions>>().Value;

        keyManagement.XmlEncryptor.Should().BeOfType<CertificateXmlEncryptor>();
    }
}
