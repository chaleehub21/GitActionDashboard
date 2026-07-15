using Dashboard.Application.Shared;
using FastEndpoints;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Dashboard.Application.Features.Webhooks.Abstract;

public abstract class WebhooksWithoutRequestAbstractEndpoint<TResponse>(ILogger logger)
    : EndpointWithoutRequestBase<TResponse>(logger)
    where TResponse : IResult
{
    public override void Configure()
    {
        this.Options(b => b.WithTags("🪝 Webhooks"));
        this.AllowAnonymous();
    }
}
