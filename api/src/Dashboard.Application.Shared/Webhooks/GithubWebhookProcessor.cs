using System.Text.Json;
using Dashboard.Application.Shared.Notifications;
using Dashboard.Application.Shared.Services.SlackService;
using Dashboard.Infrastructure.Db;

namespace Dashboard.Application.Shared.Webhooks;

public class GithubWebhookProcessor(
    DashboardDbContext db,
    IWorkflowRunBroadcaster broadcaster,
    ISlackNotifier slackNotifier)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>Parses a workflow_run event payload and idempotently upserts it. Returns false if the payload isn't a recognized workflow_run event.</summary>
    public async Task<bool> ProcessWorkflowRunAsync(byte[] payload, CancellationToken ct = default)
    {
        GithubWorkflowRunEvent? evt;
        try
        {
            evt = JsonSerializer.Deserialize<GithubWorkflowRunEvent>(payload, JsonOptions);
        }
        catch (JsonException)
        {
            return false;
        }

        if (evt?.WorkflowRun is null || evt.Repository is null)
            return false;

        var run = WorkflowRunMapper.ToWorkflowRun(evt.WorkflowRun, evt.Repository.FullName);
        var previousStatus = await WorkflowRunIngestion.UpsertAsync(db, run, ct);
        await broadcaster.RunUpdatedAsync(run, ct);
        await DeployNotificationDispatcher.DispatchAsync(slackNotifier, previousStatus, run, ct);

        return true;
    }
}
