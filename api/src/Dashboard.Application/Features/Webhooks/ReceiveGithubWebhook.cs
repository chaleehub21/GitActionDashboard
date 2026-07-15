using Dashboard.Application.Features.Webhooks.Abstract;
using Dashboard.Application.Shared.Webhooks;
using FastEndpoints;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Dashboard.Application.Features.Webhooks;

/// <summary>POST /api/webhooks/github per SPEC section 4.1. Validates X-Hub-Signature-256 before processing.</summary>
public class ReceiveGithubWebhookEndpoint(
    GithubWebhookProcessor processor, IConfiguration configuration, ILogger<ReceiveGithubWebhookEndpoint> logger)
    : WebhooksWithoutRequestAbstractEndpoint<Results<Ok, ProblemHttpResult>>(logger)
{
    public override void Configure()
    {
        base.Configure();
        this.Post("/webhooks/github");
    }

    protected override async Task<Results<Ok, ProblemHttpResult>> HandleRequestAsync(CancellationToken ct)
    {
        using var ms = new MemoryStream();
        await HttpContext.Request.Body.CopyToAsync(ms, ct);
        var payload = ms.ToArray();

        var signature = HttpContext.Request.Headers["X-Hub-Signature-256"].ToString();
        var secret = configuration["GITHUB_WEBHOOK_SECRET"] ?? string.Empty;

        if (!GithubSignatureValidator.IsValid(payload, signature, secret))
        {
            Logger.LogWarning("Rejected GitHub webhook: invalid X-Hub-Signature-256");
            return TypedResults.Problem(detail: "invalid signature", statusCode: StatusCodes.Status401Unauthorized);
        }

        var eventType = HttpContext.Request.Headers["X-GitHub-Event"].ToString();
        var deliveryId = HttpContext.Request.Headers["X-GitHub-Delivery"].ToString();

        if (eventType is "workflow_run" or "workflow_job")
        {
            var processed = await processor.ProcessWorkflowRunAsync(payload, ct);
            Logger.LogInformation(
                "Webhook {DeliveryId} ({EventType}) processed={Processed}", deliveryId, eventType, processed);
        }

        return TypedResults.Ok();
    }
}
