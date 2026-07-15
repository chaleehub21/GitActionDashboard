using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Dashboard.Application.Shared.Webhooks;
using Microsoft.Extensions.Logging;

namespace Dashboard.Application.Shared.Services.GithubService;

/// <summary>
/// Polls GET /repos/{owner}/{repo}/actions/runs as a fallback for missed webhooks (SPEC section 4.2).
/// Uses ETags for conditional requests and logs remaining rate-limit budget.
/// </summary>
public class GithubActionsPollingClient(
    HttpClient httpClient, GithubAppAuthenticator authenticator, ILogger<GithubActionsPollingClient> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly ConcurrentDictionary<string, string> _etagsByRepo = new();

    public async Task<IReadOnlyList<GithubWorkflowRun>> GetRecentRunsAsync(string repoFullName, CancellationToken ct)
    {
        var token = await authenticator.GetInstallationTokenAsync(httpClient, ct);

        using var request = new HttpRequestMessage(
            HttpMethod.Get, $"https://api.github.com/repos/{repoFullName}/actions/runs?per_page=30");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        request.Headers.UserAgent.Add(new ProductInfoHeaderValue("actions-dashboard", "1.0"));

        if (_etagsByRepo.TryGetValue(repoFullName, out var etag))
            request.Headers.IfNoneMatch.Add(new EntityTagHeaderValue(etag));

        using var response = await httpClient.SendAsync(request, ct);

        if (response.Headers.TryGetValues("X-RateLimit-Remaining", out var remaining))
            logger.LogDebug("GitHub API rate limit remaining: {Remaining}", remaining.First());

        if (response.StatusCode == HttpStatusCode.NotModified)
            return [];

        response.EnsureSuccessStatusCode();

        if (response.Headers.ETag is not null)
            _etagsByRepo[repoFullName] = response.Headers.ETag.Tag;

        var body = await response.Content.ReadFromJsonAsync<RunsListResponse>(JsonOptions, ct);
        return body?.WorkflowRuns ?? [];
    }

    private class RunsListResponse
    {
        [JsonPropertyName("workflow_runs")]
        public List<GithubWorkflowRun> WorkflowRuns { get; set; } = [];
    }
}
