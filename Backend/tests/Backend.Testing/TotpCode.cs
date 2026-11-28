using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Backend.Testing;

/// <summary>The codes an authenticator app shows for a key, computed as RFC 6238 prescribes.</summary>
public static class TotpCode
{
    /// <summary>A code no authenticator app ever shows: it is not a number.</summary>
    public const string Wrong = "abcdef";

    private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    private const int BitsPerBase32Char = 5;

    private const int BitsPerByte = 8;

    private const int StepSeconds = 30;

    private const int Modulus = 1_000_000;

    private const string Format = "D6";

    /// <summary>Computes the code an authenticator app shows now for a key.</summary>
    /// <param name="base32Key">The key, as Identity shares it with the authenticator app.</param>
    /// <returns>The six-digit code of the current time step.</returns>
    public static string Current(string base32Key)
    {
        var step = new byte[sizeof(long)];
        BinaryPrimitives.WriteInt64BigEndian(step, TimeProvider.System.GetUtcNow().ToUnixTimeSeconds() / StepSeconds);
        var hash = HMACSHA1.HashData(DecodeBase32(base32Key), step);
        var offset = hash[^1] & 0x0F;
        var binary = BinaryPrimitives.ReadInt32BigEndian(hash.AsSpan(offset)) & int.MaxValue;
        return (binary % Modulus).ToString(Format);
    }

    private static byte[] DecodeBase32(string base32)
    {
        var bits = string.Concat(base32.TrimEnd('=').ToUpperInvariant()
            .Select(character => Convert.ToString(Base32Alphabet.IndexOf(character), 2).PadLeft(BitsPerBase32Char, '0')));
        return Enumerable.Range(0, bits.Length / BitsPerByte)
            .Select(index => Convert.ToByte(bits.Substring(index * BitsPerByte, BitsPerByte), 2))
            .ToArray();
    }
}
