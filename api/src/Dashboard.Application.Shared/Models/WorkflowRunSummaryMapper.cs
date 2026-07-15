using Dashboard.Domain.Entities;

namespace Dashboard.Application.Shared.Models;

public static class WorkflowRunSummaryMapper
{
    public static WorkflowRunSummary ToSummary(this WorkflowRun run) => new(
        run.Id,
        run.Repo,
        run.WorkflowName,
        run.RunNumber,
        run.RunAttempt,
        run.Branch,
        run.Actor,
        run.Status,
        run.Conclusion,
        run.StartedAt,
        run.CompletedAt,
        run.DurationSec);
}
