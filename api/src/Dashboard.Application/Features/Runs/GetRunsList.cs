using Dashboard.Application.Features.Runs.Abstract;
using Dashboard.Application.Shared.Models;
using Dashboard.Infrastructure.Db;
using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Dashboard.Application.Features.Runs;

public record GetRunsListRequest
{
    public string? Repo { get; init; }
    public string? Status { get; init; }
    public string? Branch { get; init; }
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public record GetRunsListResponse(List<WorkflowRunSummary> Items, int TotalCount, int Page, int PageSize);

/// <summary>GET /api/runs — list runs, filterable and paginated (SPEC section 6, 7.2).</summary>
public class GetRunsListEndpoint(DashboardDbContext db, ILogger<GetRunsListEndpoint> logger)
    : RunsAbstractEndpoint<GetRunsListRequest, Ok<GetRunsListResponse>>(logger)
{
    public override void Configure()
    {
        base.Configure();
        this.Get("/runs");
    }

    protected override async Task<Ok<GetRunsListResponse>> HandleRequestAsync(GetRunsListRequest req, CancellationToken ct)
    {
        var pageSize = req.PageSize is > 0 and <= 200 ? req.PageSize : 20;
        var page = req.Page > 0 ? req.Page : 1;

        var query = db.WorkflowRuns.Where(r =>
            (req.Repo == null || r.Repo == req.Repo) &&
            (req.Status == null || r.Status == req.Status) &&
            (req.Branch == null || r.Branch == req.Branch) &&
            (req.From == null || r.StartedAt >= req.From) &&
            (req.To == null || r.StartedAt <= req.To));

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(r => r.StartedAt ?? r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return TypedResults.Ok(new GetRunsListResponse(
            items.Select(r => r.ToSummary()).ToList(), totalCount, page, pageSize));
    }
}
