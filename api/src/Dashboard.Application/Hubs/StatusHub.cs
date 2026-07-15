using Microsoft.AspNetCore.SignalR;

namespace Dashboard.Application.Hubs;

/// <summary>WS /hub/status — broadcast-only live run status (SPEC section 3, 6). No client-invokable methods yet.</summary>
public class StatusHub : Hub;
