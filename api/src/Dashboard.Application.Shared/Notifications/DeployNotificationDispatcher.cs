using Dashboard.Application.Shared.Services.SlackService;
using Dashboard.Domain.Entities;

namespace Dashboard.Application.Shared.Notifications;

/// <summary>
/// Sends the "deploy started" / "deploy finished" Slack messages on a run's first transition into
/// in_progress / completed. Comparing against the row's previous status (returned by the upsert)
/// makes this safe against webhook redelivery and repeated polling of the same run.
/// </summary>
public static class DeployNotificationDispatcher
{
    public static Task DispatchAsync(
        ISlackNotifier notifier, string? previousStatus, WorkflowRun run, CancellationToken ct = default)
    {
        if (previousStatus != "in_progress" && run.Status == "in_progress")
            return notifier.SendAsync($"กำลังทำการ :rocket: Deploy {run.Repo} ครับ", ct);

        if (previousStatus != "completed" && run.Status == "completed")
            return notifier.SendAsync($"ทำการ :rocket: Deploy {run.Repo} แล้วครับ", ct);

        return Task.CompletedTask;
    }
}
