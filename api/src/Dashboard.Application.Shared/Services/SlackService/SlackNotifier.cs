using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Dashboard.Application.Shared.Services.SlackService;

public class SlackNotifier(HttpClient httpClient, IConfiguration configuration, ILogger<SlackNotifier> logger)
    : ISlackNotifier
{
    public async Task SendAsync(string message, CancellationToken ct = default)
    {
        var webhookUrl = configuration["SLACK_WEBHOOK_URL"];
        if (string.IsNullOrWhiteSpace(webhookUrl))
        {
            logger.LogDebug("SLACK_WEBHOOK_URL not configured; skipping Slack notification");
            return;
        }

        try
        {
            using var response = await httpClient.PostAsJsonAsync(webhookUrl, new { text = message }, ct);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Slack webhook returned {StatusCode} for message {Message}", response.StatusCode, message);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // A broken Slack webhook must never break the ingest pipeline.
            logger.LogWarning(ex, "Failed to send Slack notification: {Message}", message);
        }
    }
}
