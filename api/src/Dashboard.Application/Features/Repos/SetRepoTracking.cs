using Dashboard.Application.Features.Repos.Abstract;
using Dashboard.Domain.Entities;
using Dashboard.Infrastructure.Db;
using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Dashboard.Application.Features.Repos;

public record SetRepoTrackingRequest
{
    public string Owner { get; init; } = default!;
    public string Name { get; init; } = default!;
    public bool Enabled { get; init; }
}

/// <summary>PUT /api/repos/{owner}/{name}/tracking — enable/disable tracking for a repo (SPEC section 6, 14).</summary>
public class SetRepoTrackingEndpoint(DashboardDbContext db, ILogger<SetRepoTrackingEndpoint> logger)
    : ReposAbstractEndpoint<SetRepoTrackingRequest, NoContent>(logger)
{
    public override void Configure()
    {
        base.Configure();
        this.Put("/repos/{owner}/{name}/tracking");
    }

    protected override async Task<NoContent> HandleRequestAsync(SetRepoTrackingRequest req, CancellationToken ct)
    {
        var repoName = $"{req.Owner}/{req.Name}";
        var existing = await db.TrackedRepos.FirstOrDefaultAsync(r => r.Repo == repoName, ct);

        if (existing is null)
        {
            db.TrackedRepos.Add(new TrackedRepo
            {
                Repo = repoName,
                Enabled = req.Enabled,
                // TODO: populate AddedBy from the authenticated user once GitHub OAuth login (SPEC section 10) is implemented.
                AddedBy = null,
                AddedAt = DateTimeOffset.UtcNow,
            });
        }
        else
        {
            existing.Enabled = req.Enabled;
        }

        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
