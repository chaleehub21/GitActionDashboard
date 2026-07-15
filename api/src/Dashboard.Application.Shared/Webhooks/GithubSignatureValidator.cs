using System.Security.Cryptography;
using System.Text;

namespace Dashboard.Application.Shared.Webhooks;

/// <summary>Validates GitHub's X-Hub-Signature-256 header (HMAC SHA-256) per SPEC section 4.1.</summary>
public static class GithubSignatureValidator
{
    private const string Prefix = "sha256=";

    public static bool IsValid(ReadOnlySpan<byte> payload, string? signatureHeader, string secret)
    {
        if (string.IsNullOrEmpty(signatureHeader) || !signatureHeader.StartsWith(Prefix, StringComparison.Ordinal))
            return false;

        var providedHex = signatureHeader.AsSpan(Prefix.Length);

        Span<byte> computedHash = stackalloc byte[32];
        var secretBytes = Encoding.UTF8.GetBytes(secret);
        HMACSHA256.HashData(secretBytes, payload, computedHash);

        Span<byte> providedHash = stackalloc byte[32];
        if (!TryParseHex(providedHex, providedHash))
            return false;

        return CryptographicOperations.FixedTimeEquals(computedHash, providedHash);
    }

    private static bool TryParseHex(ReadOnlySpan<char> hex, Span<byte> destination)
    {
        if (hex.Length != destination.Length * 2)
            return false;

        for (var i = 0; i < destination.Length; i++)
        {
            if (!byte.TryParse(hex.Slice(i * 2, 2), System.Globalization.NumberStyles.HexNumber, null, out var b))
                return false;
            destination[i] = b;
        }
        return true;
    }
}
