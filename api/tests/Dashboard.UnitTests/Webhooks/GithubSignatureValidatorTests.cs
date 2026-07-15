using System.Security.Cryptography;
using System.Text;
using Dashboard.Application.Shared.Webhooks;
using FluentAssertions;
using Xunit;

namespace Dashboard.UnitTests.Webhooks;

public class GithubSignatureValidatorTests
{
    private const string Secret = "test-webhook-secret";

    [Fact]
    public void IsValid_returns_true_for_correctly_signed_payload()
    {
        var payload = Encoding.UTF8.GetBytes("""{"action":"completed"}""");
        var signature = ComputeSignature(payload, Secret);

        GithubSignatureValidator.IsValid(payload, signature, Secret).Should().BeTrue();
    }

    [Fact]
    public void IsValid_returns_false_when_secret_does_not_match()
    {
        var payload = Encoding.UTF8.GetBytes("""{"action":"completed"}""");
        var signature = ComputeSignature(payload, "wrong-secret");

        GithubSignatureValidator.IsValid(payload, signature, Secret).Should().BeFalse();
    }

    [Fact]
    public void IsValid_returns_false_when_payload_is_tampered()
    {
        var originalPayload = Encoding.UTF8.GetBytes("""{"action":"completed"}""");
        var signature = ComputeSignature(originalPayload, Secret);
        var tamperedPayload = Encoding.UTF8.GetBytes("""{"action":"cancelled"}""");

        GithubSignatureValidator.IsValid(tamperedPayload, signature, Secret).Should().BeFalse();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-valid-signature")]
    [InlineData("sha1=deadbeef")]
    public void IsValid_returns_false_for_missing_or_malformed_header(string? header)
    {
        var payload = Encoding.UTF8.GetBytes("""{"action":"completed"}""");

        GithubSignatureValidator.IsValid(payload, header, Secret).Should().BeFalse();
    }

    private static string ComputeSignature(byte[] payload, string secret)
    {
        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), payload);
        return "sha256=" + Convert.ToHexString(hash).ToLowerInvariant();
    }
}
