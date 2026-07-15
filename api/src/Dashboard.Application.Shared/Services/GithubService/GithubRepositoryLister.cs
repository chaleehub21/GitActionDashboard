using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Dashboard.Application.Shared.Services.GithubService;

/// <summary>GET /installation/repositories — all repos visible to this GitHub App installation.</summary>
public class GithubRepositoryLister(HttpClient httpClient, GithubAppAuthenticator authenticator)
    : IAvailableRepositoryLister
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<IReadOnlyList<string>> ListInstalledRepoFullNamesAsync(CancellationToken ct = default)
    {
        var token = await authenticator.GetInstallationTokenAsync(httpClient, ct);
        var results = new List<string>();
        var page = 1;

        while (true)
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get, $"https://api.github.com/installation/repositories?per_page=100&page={page}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            request.Headers.UserAgent.Add(new ProductInfoHeaderValue("actions-dashboard", "1.0"));

            using var response = await httpClient.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();

            var body = await response.Content.ReadFromJsonAsync<InstallationRepositoriesResponse>(JsonOptions, ct);
            if (body?.Repositories is not { Count: > 0 } repos)
                break;

            results.AddRange(repos.Select(r => r.FullName));
            if (repos.Count < 100)
                break;

            page++;
        }

        return results;
    }

    private class InstallationRepositoriesResponse
    {
        [JsonPropertyName("repositories")]
        public List<RepoDto> Repositories { get; set; } = [];
    }

    private class RepoDto
    {
        [JsonPropertyName("full_name")]
        public string FullName { get; set; } = default!;
    }
}
