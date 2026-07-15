using Dashboard.Application.Shared;
using FastEndpoints;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Dashboard.Application.Features.Repos.Abstract;

public abstract class ReposAbstractEndpoint<TRequest, TResponse>(ILogger logger)
    : EndpointBase<TRequest, TResponse>(logger)
    where TRequest : notnull
    where TResponse : IResult
{
    public override void Configure()
    {
        this.Options(b => b.WithTags("📦 Repos"));
        this.AllowAnonymous();
    }
}

public abstract class ReposWithoutRequestAbstractEndpoint<TResponse>(ILogger logger)
    : EndpointWithoutRequestBase<TResponse>(logger)
    where TResponse : IResult
{
    public override void Configure()
    {
        this.Options(b => b.WithTags("📦 Repos"));
        this.AllowAnonymous();
    }
}
