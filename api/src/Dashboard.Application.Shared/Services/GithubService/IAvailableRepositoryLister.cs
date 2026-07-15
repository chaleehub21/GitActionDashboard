namespace Dashboard.Application.Shared.Services.GithubService;

/// <summary>Lists repos the GitHub App installation can see (SPEC section 12.1 step 6: installed on all org repos).</summary>
public interface IAvailableRepositoryLister
{
    Task<IReadOnlyList<string>> ListInstalledRepoFullNamesAsync(CancellationToken ct = default);
}
