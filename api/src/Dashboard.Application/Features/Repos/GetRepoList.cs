using Dashboard.Application.Features.Repos.Abstract;
using Dashboard.Application.Shared.Models;
using Dashboard.Infrastructure.Db;
using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Dashboard.Application.Features.Repos;

public record RepoOverviewResponse(string Repo, bool Enabled, WorkflowRunSummary? LatestRun);

/// <summary>GET /api/repos — tracked repositories + latest run status (SPEC section 6, 7.1).</summary>
public class GetRepoListEndpoint(DashboardDbContext db, ILogger<GetRepoListEndpoint> logger)
    : ReposWithoutRequestAbstractEndpoint<Ok<List<RepoOverviewResponse>>>(logger)
{
    public override void Configure()
    {
        base.Configure();
        this.Get("/repos");
    }

    protected override async Task<Ok<List<RepoOverviewResponse>>> HandleRequestAsync(CancellationToken ct)
    {
        var trackedRepos = await db.TrackedRepos.Where(r => r.Enabled).ToListAsync(ct);
        var repoNames = trackedRepos.Select(r => r.Repo).ToList();

        var latestPerRepo = db.WorkflowRuns
            .Where(r => repoNames.Contains(r.Repo))
            .GroupBy(r => r.Repo)
            .Select(g => new { Repo = g.Key, LatestAt = g.Max(r => r.StartedAt ?? r.CreatedAt) });

        var latestRuns = await db.WorkflowRuns
            .Where(r => repoNames.Contains(r.Repo))
            .Join(
                latestPerRepo,
                r => new { r.Repo, At = r.StartedAt ?? r.CreatedAt },
                m => new { m.Repo, At = m.LatestAt },
                (r, _) => r)
            .ToListAsync(ct);

        var latestByRepo = latestRuns.GroupBy(r => r.Repo).ToDictionary(g => g.Key, g => g.First());

        var response = trackedRepos.Select(tr => new RepoOverviewResponse(
            tr.Repo,
            tr.Enabled,
            latestByRepo.TryGetValue(tr.Repo, out var run) ? run.ToSummary() : null)).ToList();

        return TypedResults.Ok(response);
    }
}
