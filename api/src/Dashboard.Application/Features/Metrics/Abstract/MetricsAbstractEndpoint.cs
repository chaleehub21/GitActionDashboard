using Dashboard.Application.Shared;
using FastEndpoints;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Dashboard.Application.Features.Metrics.Abstract;

public abstract class MetricsAbstractEndpoint<TRequest, TResponse>(ILogger logger)
    : EndpointBase<TRequest, TResponse>(logger)
    where TRequest : notnull
    where TResponse : IResult
{
    public override void Configure()
    {
        this.Options(b => b.WithTags("📈 Metrics"));
        this.AllowAnonymous();
    }
}
