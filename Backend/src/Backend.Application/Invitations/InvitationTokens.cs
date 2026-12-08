using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Backend.Application.Invitations;

/// <summary>The secret tokens of the invitation links: only their hash is stored, the token itself is sent by email only.</summary>
public static class InvitationTokens
{
    private const int TokenBytes = 32;

    /// <summary>Creates a new random token.</summary>
    /// <returns>The token, for the invitation link, and its hash, to store.</returns>
    public static (string Token, string Hash) Create()
    {
        var token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(TokenBytes));
        return (token, HashOf(token));
    }

    /// <summary>Tells whether a token is the one whose hash was stored, in constant time.</summary>
    /// <param name="token">The token from the invitation link.</param>
    /// <param name="hash">The stored hash.</param>
    /// <returns>Whether the token matches the hash.</returns>
    public static bool Matches(string token, string hash) =>
        CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(HashOf(token)), Encoding.ASCII.GetBytes(hash));

    private static string HashOf(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
