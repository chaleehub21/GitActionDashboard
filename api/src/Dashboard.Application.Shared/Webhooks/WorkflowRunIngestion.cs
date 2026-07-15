using Dashboard.Domain.Entities;
using Dashboard.Infrastructure.Db;
using Microsoft.EntityFrameworkCore;

namespace Dashboard.Application.Shared.Webhooks;

/// <summary>
/// Idempotent upsert keyed on (Id, RunAttempt) per SPEC section 4.1, shared by the webhook processor
/// and the polling worker. Returns the run's status before this upsert (null if the row didn't exist
/// yet), so callers can detect status transitions (e.g. for deploy-start/deploy-finished
/// notifications) without a separate read that could race with a concurrent webhook/polling upsert
/// for the same run.
/// </summary>
public static class WorkflowRunIngestion
{
    public static async Task<string?> UpsertAsync(DashboardDbContext db, WorkflowRun run, CancellationToken ct = default)
    {
        var existing = await db.WorkflowRuns
            .FirstOrDefaultAsync(r => r.Id == run.Id && r.RunAttempt == run.RunAttempt, ct);

        var previousStatus = existing?.Status;
        var now = DateTimeOffset.UtcNow;

        if (existing is null)
        {
            run.CreatedAt = now;
            run.UpdatedAt = now;
            db.WorkflowRuns.Add(run);
        }
        else
        {
            existing.Status = run.Status;
            existing.Conclusion = run.Conclusion;
            existing.StartedAt = run.StartedAt;
            existing.CompletedAt = run.CompletedAt;
            existing.UpdatedAt = now;
        }

        await db.SaveChangesAsync(ct);
        return previousStatus;
    }
}
