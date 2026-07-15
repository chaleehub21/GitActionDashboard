using Dashboard.Application.Hubs;
using Dashboard.Application.Shared.Models;
using Dashboard.Application.Shared.Notifications;
using Dashboard.Domain.Entities;
using Microsoft.AspNetCore.SignalR;

namespace Dashboard.Application.Notifications;

public class SignalRWorkflowRunBroadcaster(IHubContext<StatusHub> hubContext) : IWorkflowRunBroadcaster
{
    public Task RunUpdatedAsync(WorkflowRun run, CancellationToken ct = default) =>
        hubContext.Clients.All.SendAsync("RunUpdated", run.ToSummary(), ct);
}
