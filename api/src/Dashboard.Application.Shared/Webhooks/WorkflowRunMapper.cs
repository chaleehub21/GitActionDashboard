using Dashboard.Domain.Entities;

namespace Dashboard.Application.Shared.Webhooks;

public static class WorkflowRunMapper
{
    public static WorkflowRun ToWorkflowRun(GithubWorkflowRun run, string repoFullName)
    {
        var startedAt = run.RunStartedAt;
        var completedAt = run.Status == "completed" ? run.UpdatedAt : null;

        return new WorkflowRun
        {
            Id = run.Id,
            Repo = repoFullName,
            WorkflowName = run.Name,
            RunNumber = run.RunNumber,
            RunAttempt = run.RunAttempt,
            Branch = run.HeadBranch,
            CommitSha = run.HeadSha,
            Actor = run.Actor?.Login,
            Event = run.Event,
            Status = run.Status,
            Conclusion = run.Conclusion,
            StartedAt = startedAt,
            CompletedAt = completedAt,
            // duration_sec is a DB-generated column (SPEC section 5); computed here too so
            // live SignalR broadcasts (which send this in-memory object, not a re-fetched row)
            // carry the same duration the overview board sees on its next /api/repos fetch.
            DurationSec = startedAt is not null && completedAt is not null
                ? (int)(completedAt.Value - startedAt.Value).TotalSeconds
                : null,
        };
    }
}
