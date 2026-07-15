using Dashboard.Domain.Entities;

namespace Dashboard.Application.Shared.Notifications;

/// <summary>Pushes live run status to connected clients (SPEC section 3 SignalR hub, section 6 WS /hub/status).</summary>
public interface IWorkflowRunBroadcaster
{
    Task RunUpdatedAsync(WorkflowRun run, CancellationToken ct = default);
}
