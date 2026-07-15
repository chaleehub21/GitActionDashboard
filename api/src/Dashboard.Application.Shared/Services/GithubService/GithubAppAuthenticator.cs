using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;

namespace Dashboard.Application.Shared.Services.GithubService;

/// <summary>
/// Mints short-lived GitHub App installation access tokens (SPEC section 12.1 / 12.4).
/// Signs a JWT with the App's private key, then exchanges it for an installation token.
/// </summary>
public class GithubAppAuthenticator(IConfiguration configuration)
{
    private string? _cachedToken;
    private DateTimeOffset _cachedTokenExpiry = DateTimeOffset.MinValue;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public async Task<string> GetInstallationTokenAsync(HttpClient client, CancellationToken ct)
    {
        if (_cachedToken is not null && DateTimeOffset.UtcNow < _cachedTokenExpiry - TimeSpan.FromMinutes(1))
            return _cachedToken;

        await _lock.WaitAsync(ct);
        try
        {
            if (_cachedToken is not null && DateTimeOffset.UtcNow < _cachedTokenExpiry - TimeSpan.FromMinutes(1))
                return _cachedToken;

            var jwt = BuildAppJwt();
            var installationId = configuration["GITHUB_APP_INSTALLATION_ID"]
                ?? throw new InvalidOperationException("GITHUB_APP_INSTALLATION_ID not configured");

            using var request = new HttpRequestMessage(
                HttpMethod.Post, $"https://api.github.com/app/installations/{installationId}/access_tokens");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jwt);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            request.Headers.UserAgent.Add(new ProductInfoHeaderValue("actions-dashboard", "1.0"));

            using var response = await client.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();

            var body = await response.Content.ReadFromJsonAsync<InstallationTokenResponse>(
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }, ct)
                ?? throw new InvalidOperationException("Empty installation token response");

            _cachedToken = body.Token;
            _cachedTokenExpiry = body.ExpiresAt;
            return _cachedToken;
        }
        finally
        {
            _lock.Release();
        }
    }

    private string BuildAppJwt()
    {
        var appId = configuration["GITHUB_APP_ID"]
            ?? throw new InvalidOperationException("GITHUB_APP_ID not configured");
        var privateKeyBase64 = configuration["GITHUB_APP_PRIVATE_KEY"]
            ?? throw new InvalidOperationException("GITHUB_APP_PRIVATE_KEY not configured");
        var pem = Encoding.UTF8.GetString(Convert.FromBase64String(privateKeyBase64));

        using var rsa = RSA.Create();
        rsa.ImportFromPem(pem);

        var now = DateTimeOffset.UtcNow;
        var header = Base64UrlEncode("""{"alg":"RS256","typ":"JWT"}"""u8.ToArray());
        var payloadJson = JsonSerializer.Serialize(new
        {
            iat = now.AddSeconds(-60).ToUnixTimeSeconds(),
            exp = now.AddMinutes(9).ToUnixTimeSeconds(),
            iss = appId,
        });
        var payload = Base64UrlEncode(Encoding.UTF8.GetBytes(payloadJson));

        var unsigned = $"{header}.{payload}";
        var signature = rsa.SignData(
            Encoding.UTF8.GetBytes(unsigned), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);

        return $"{unsigned}.{Base64UrlEncode(signature)}";
    }

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private class InstallationTokenResponse
    {
        public string Token { get; set; } = default!;

        [JsonPropertyName("expires_at")]
        public DateTimeOffset ExpiresAt { get; set; }
    }
}
