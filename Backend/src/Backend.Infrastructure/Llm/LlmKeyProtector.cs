using Backend.Application.Common.Abstractions;
using Microsoft.AspNetCore.DataProtection;

namespace Backend.Infrastructure.Llm;

/// <summary>Encrypts and decrypts the provider keys of the tenants with the Data Protection key ring.</summary>
public sealed class LlmKeyProtector : ILlmKeyProtector
{
    private const string Purpose = "Backend.Llm.ProviderKey";

    private readonly IDataProtector _protector;

    public LlmKeyProtector(IDataProtectionProvider dataProtectionProvider)
    {
        _protector = dataProtectionProvider.CreateProtector(Purpose);
    }

    public string Protect(string apiKey) => _protector.Protect(apiKey);

    /// <summary>Decrypts a stored key, only to send it to its provider.</summary>
    /// <param name="protectedKey">The encrypted key.</param>
    /// <returns>The key in clear.</returns>
    public string Unprotect(string protectedKey) => _protector.Unprotect(protectedKey);
}
