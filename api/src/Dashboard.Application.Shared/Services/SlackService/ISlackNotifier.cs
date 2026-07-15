namespace Dashboard.Application.Shared.Services.SlackService;

/// <summary>Sends messages to the configured Slack incoming webhook (SPEC section 12.3).</summary>
public interface ISlackNotifier
{
    Task SendAsync(string message, CancellationToken ct = default);
}
