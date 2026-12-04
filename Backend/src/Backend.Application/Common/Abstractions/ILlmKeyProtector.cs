namespace Backend.Application.Common.Abstractions;

/// <summary>Encrypts the provider keys of the tenants, so they are unreadable at rest.</summary>
public interface ILlmKeyProtector
{
    /// <summary>Encrypts a key before it is stored.</summary>
    /// <param name="apiKey">The key in clear.</param>
    /// <returns>The encrypted key.</returns>
    public string Protect(string apiKey);
}
