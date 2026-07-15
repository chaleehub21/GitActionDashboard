using Dashboard.Application.Features.Repos.Abstract;
using Dashboard.Application.Shared.Services.GithubService;
using Dashboard.Infrastructure.Db;
using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Dashboard.Application.Features.Repos;

public record AvailableRepoResponse(string Repo, bool IsTracked);

/// <summary>GET /api/repos/available — all org repos visible to the GitHub App installation (SPEC section 6, 12.1).</summary>
public class GetAvailableRepoListEndpoint(
    IAvailableRepositoryLister repositoryLister, DashboardDbContext db, ILogger<GetAvailableRepoListEndpoint> logger)
    : ReposWithoutRequestAbstractEndpoint<Ok<List<AvailableRepoResponse>>>(logger)
{
    public override void Configure()
    {
        base.Configure();
        this.Get("/repos/available");
    }

    protected override async Task<Ok<List<AvailableRepoResponse>>> HandleRequestAsync(CancellationToken ct)
    {
        var installedRepos = await repositoryLister.ListInstalledRepoFullNamesAsync(ct);
        var trackedRepoNames = await db.TrackedRepos
            .Where(r => r.Enabled)
            .Select(r => r.Repo)
            .ToListAsync(ct);
        var trackedSet = trackedRepoNames.ToHashSet(StringComparer.OrdinalIgnoreCase);

        var response = installedRepos
            .Select(repo => new AvailableRepoResponse(repo, trackedSet.Contains(repo)))
            .ToList();

        return TypedResults.Ok(response);
    }
}
