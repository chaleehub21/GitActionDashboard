using Dashboard.Application.Features.Runs.Abstract;
using Dashboard.Application.Shared.Models;
using Dashboard.Infrastructure.Db;
using FastEndpoints;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Dashboard.Application.Features.Runs;

public record GetRunByIdRequest
{
    public long Id { get; init; }
}

/// <summary>
/// GET /api/runs/{id} — run detail (SPEC section 6, 7.3).
/// Job/step breakdown is not returned: the data model (SPEC section 5) only stores run-level rows,
/// not individual jobs/steps, so callers should link out to the GitHub run page for that detail.
/// </summary>
public class GetRunByIdEndpoint(DashboardDbContext db, ILogger<GetRunByIdEndpoint> logger)
    : RunsAbstractEndpoint<GetRunByIdRequest, Results<Ok<WorkflowRunSummary>, NotFound>>(logger)
{
    public override void Configure()
    {
        base.Configure();
        this.Get("/runs/{id}");
    }

    protected override async Task<Results<Ok<WorkflowRunSummary>, NotFound>> HandleRequestAsync(
        GetRunByIdRequest req, CancellationToken ct)
    {
        var run = await db.WorkflowRuns
            .Where(r => r.Id == req.Id)
            .OrderByDescending(r => r.RunAttempt)
            .FirstOrDefaultAsync(ct);

        return run is null ? TypedResults.NotFound() : TypedResults.Ok(run.ToSummary());
    }
}
