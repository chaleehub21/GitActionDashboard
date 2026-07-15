using Dashboard.Application.Features.Metrics.Abstract;
using Dashboard.Infrastructure.Db;
using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Dashboard.Application.Features.Metrics;

public record GetMetricsSummaryRequest
{
    public string? Repo { get; init; }
    public int Days { get; init; } = 7;
}

public record MetricsSummaryResponse(
    int WindowDays, int TotalRuns, int SuccessCount, int FailureCount, double SuccessRate, double AvgDurationSec);

/// <summary>GET /api/metrics/summary — success rate, avg duration, failure count for a window (SPEC section 6, 7.4).</summary>
public class GetMetricsSummaryEndpoint(DashboardDbContext db, ILogger<GetMetricsSummaryEndpoint> logger)
    : MetricsAbstractEndpoint<GetMetricsSummaryRequest, Ok<MetricsSummaryResponse>>(logger)
{
    public override void Configure()
    {
        base.Configure();
        this.Get("/metrics/summary");
    }

    protected override async Task<Ok<MetricsSummaryResponse>> HandleRequestAsync(
        GetMetricsSummaryRequest req, CancellationToken ct)
    {
        var windowDays = req.Days is 7 or 30 ? req.Days : 7;
        var cutoff = DateTimeOffset.UtcNow.AddDays(-windowDays);

        var query = db.WorkflowRuns.Where(r =>
            r.CompletedAt >= cutoff && (req.Repo == null || r.Repo == req.Repo));

        var aggregate = await query
            .GroupBy(_ => 1)
            .Select(g => new
            {
                TotalRuns = g.Count(),
                SuccessCount = g.Count(r => r.Conclusion == "success"),
                FailureCount = g.Count(r => r.Conclusion == "failure"),
                AvgDurationSec = g.Average(r => (double?)r.DurationSec) ?? 0,
            })
            .FirstOrDefaultAsync(ct);

        return TypedResults.Ok(new MetricsSummaryResponse(
            WindowDays: windowDays,
            TotalRuns: aggregate?.TotalRuns ?? 0,
            SuccessCount: aggregate?.SuccessCount ?? 0,
            FailureCount: aggregate?.FailureCount ?? 0,
            AvgDurationSec: aggregate?.AvgDurationSec ?? 0,
            SuccessRate: (aggregate?.TotalRuns ?? 0) == 0 ? 0 : (double)aggregate!.SuccessCount / aggregate.TotalRuns));
    }
}
