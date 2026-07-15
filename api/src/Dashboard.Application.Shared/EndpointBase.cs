using FastEndpoints;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Dashboard.Application.Shared;

/// <summary>
/// Base for endpoints that take a request. Adds uniform logging (entry, exceptions, non-success
/// status codes) and forces implementers to only write <see cref="HandleRequestAsync"/>.
/// </summary>
public abstract class EndpointBase<TRequest, TResponse>(ILogger logger) : Endpoint<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : IResult
{
    public sealed override async Task HandleAsync(TRequest req, CancellationToken ct)
    {
        logger.LogDebug("{Endpoint} handling request", GetType().Name);

        try
        {
            var result = await HandleRequestAsync(req, ct);

            if (result is IStatusCodeHttpResult { StatusCode: >= 400 } statusResult)
                logger.LogWarning("{Endpoint} returned {StatusCode}", GetType().Name, statusResult.StatusCode);

            await Send.ResultAsync(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Endpoint} threw an unhandled exception", GetType().Name);
            throw;
        }
    }

    protected abstract Task<TResponse> HandleRequestAsync(TRequest req, CancellationToken ct);
}

/// <summary>Base for endpoints with no request body — same logging contract as <see cref="EndpointBase{TRequest,TResponse}"/>.</summary>
public abstract class EndpointWithoutRequestBase<TResponse>(ILogger logger) : EndpointWithoutRequest<TResponse>
    where TResponse : IResult
{
    public sealed override async Task HandleAsync(CancellationToken ct)
    {
        logger.LogDebug("{Endpoint} handling request", GetType().Name);

        try
        {
            var result = await HandleRequestAsync(ct);

            if (result is IStatusCodeHttpResult { StatusCode: >= 400 } statusResult)
                logger.LogWarning("{Endpoint} returned {StatusCode}", GetType().Name, statusResult.StatusCode);

            await Send.ResultAsync(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Endpoint} threw an unhandled exception", GetType().Name);
            throw;
        }
    }

    protected abstract Task<TResponse> HandleRequestAsync(CancellationToken ct);
}
