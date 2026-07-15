using Dashboard.Application.Shared.Notifications;
using Dashboard.Application.Shared.Services.GithubService;
using Dashboard.Application.Shared.Services.SlackService;
using Dashboard.Application.Shared.Webhooks;
using Dashboard.Infrastructure.Db;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Dashboard.Application.Shared.Polling;

/// <summary>
/// Background worker: reconciles missed webhook events on an interval (default 60s) per SPEC
/// section 4.2. Interval is configurable via POLLING_INTERVAL_SECONDS.
/// </summary>
public class WorkflowRunPollingWorker(
    IServiceScopeFactory scopeFactory, IConfiguration configuration, ILogger<WorkflowRunPollingWorker> logger)
    : BackgroundService
{
    private const int DefaultIntervalSeconds = 60;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(GetInterval());
        do
        {
            try
            {
                await PollAllTrackedReposAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Polling cycle failed");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private TimeSpan GetInterval()
    {
        var seconds = int.TryParse(configuration["POLLING_INTERVAL_SECONDS"], out var configured) && configured > 0
            ? configured
            : DefaultIntervalSeconds;

        return TimeSpan.FromSeconds(seconds);
    }

    private async Task PollAllTrackedReposAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DashboardDbContext>();
        var pollingClient = scope.ServiceProvider.GetRequiredService<GithubActionsPollingClient>();
        var broadcaster = scope.ServiceProvider.GetRequiredService<IWorkflowRunBroadcaster>();
        var slackNotifier = scope.ServiceProvider.GetRequiredService<ISlackNotifier>();

        var repos = await db.TrackedRepos.Where(r => r.Enabled).ToListAsync(ct);

        foreach (var repo in repos)
        {
            try
            {
                var runs = await pollingClient.GetRecentRunsAsync(repo.Repo, ct);
                foreach (var run in runs)
                {
                    var mapped = WorkflowRunMapper.ToWorkflowRun(run, repo.Repo);
                    var previousStatus = await WorkflowRunIngestion.UpsertAsync(db, mapped, ct);
                    await broadcaster.RunUpdatedAsync(mapped, ct);
                    await DeployNotificationDispatcher.DispatchAsync(slackNotifier, previousStatus, mapped, ct);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Polling failed for repo {Repo}", repo.Repo);
            }
        }
    }
}
