using Dashboard.Application.Shared.Webhooks;
using Dashboard.Domain.Entities;
using Dashboard.Infrastructure.Db;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using Xunit;

namespace Dashboard.IntegrationTests;

public class WorkflowRunQueriesTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();
    private DashboardDbContext _db = default!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        await MigrationRunner.ApplyAsync(_postgres.GetConnectionString());
        _db = new DashboardDbContext(new DbContextOptionsBuilder<DashboardDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options);

        await Seed();
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    private async Task Seed()
    {
        await WorkflowRunIngestion.UpsertAsync(_db, new WorkflowRun
        {
            Id = 1, Repo = "org/repo-a", WorkflowName = "CI", RunNumber = 1, RunAttempt = 1,
            Branch = "main", Actor = "alice", Status = "completed", Conclusion = "success",
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-10), CompletedAt = DateTimeOffset.UtcNow.AddMinutes(-9),
        });
        await WorkflowRunIngestion.UpsertAsync(_db, new WorkflowRun
        {
            Id = 2, Repo = "org/repo-a", WorkflowName = "CI", RunNumber = 2, RunAttempt = 1,
            Branch = "main", Actor = "bob", Status = "completed", Conclusion = "failure",
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-5), CompletedAt = DateTimeOffset.UtcNow.AddMinutes(-4),
        });
        await WorkflowRunIngestion.UpsertAsync(_db, new WorkflowRun
        {
            Id = 3, Repo = "org/repo-b", WorkflowName = "Deploy", RunNumber = 1, RunAttempt = 1,
            Branch = "release", Actor = "carol", Status = "in_progress", Conclusion = null,
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-1),
        });
    }

    // Mirrors GetReposEndpoint's latest-run-per-repo join query.
    [Fact]
    public async Task Latest_run_per_repo_is_the_most_recently_started_one()
    {
        var repoNames = new[] { "org/repo-a", "org/repo-b" };

        var latestPerRepo = _db.WorkflowRuns
            .Where(r => repoNames.Contains(r.Repo))
            .GroupBy(r => r.Repo)
            .Select(g => new { Repo = g.Key, LatestAt = g.Max(r => r.StartedAt ?? r.CreatedAt) });

        var latestRuns = await _db.WorkflowRuns
            .Where(r => repoNames.Contains(r.Repo))
            .Join(
                latestPerRepo,
                r => new { r.Repo, At = r.StartedAt ?? r.CreatedAt },
                m => new { m.Repo, At = m.LatestAt },
                (r, _) => r)
            .ToListAsync();

        var latestByRepo = latestRuns.GroupBy(r => r.Repo).ToDictionary(g => g.Key, g => g.First());

        latestByRepo.Should().HaveCount(2);
        latestByRepo["org/repo-a"].Id.Should().Be(2);
        latestByRepo["org/repo-a"].Actor.Should().Be("bob");
        latestByRepo["org/repo-b"].Id.Should().Be(3);
    }

    // Mirrors GetRunsEndpoint's filter + pagination query.
    [Fact]
    public async Task Runs_can_be_filtered_by_repo_and_paginated()
    {
        var query = _db.WorkflowRuns.Where(r => r.Repo == "org/repo-a");

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderByDescending(r => r.StartedAt ?? r.CreatedAt)
            .Skip(0)
            .Take(1)
            .ToListAsync();

        totalCount.Should().Be(2);
        items.Should().HaveCount(1);
        items[0].Id.Should().Be(2); // most recent first
    }

    // Mirrors GetRunByIdEndpoint's most-recent-attempt lookup.
    [Fact]
    public async Task GetById_returns_the_matching_run()
    {
        var run = await _db.WorkflowRuns
            .Where(r => r.Id == 1)
            .OrderByDescending(r => r.RunAttempt)
            .FirstOrDefaultAsync();

        run.Should().NotBeNull();
        run!.Repo.Should().Be("org/repo-a");
        run.Conclusion.Should().Be("success");
    }

    // Mirrors GetMetricsSummaryEndpoint's aggregate query.
    [Fact]
    public async Task Metrics_summary_computes_success_rate_and_avg_duration()
    {
        var cutoff = DateTimeOffset.UtcNow.AddDays(-7);
        var query = _db.WorkflowRuns.Where(r => r.CompletedAt >= cutoff && r.Repo == "org/repo-a");

        var aggregate = await query
            .GroupBy(_ => 1)
            .Select(g => new
            {
                TotalRuns = g.Count(),
                SuccessCount = g.Count(r => r.Conclusion == "success"),
                FailureCount = g.Count(r => r.Conclusion == "failure"),
                AvgDurationSec = g.Average(r => (double?)r.DurationSec) ?? 0,
            })
            .FirstOrDefaultAsync();

        aggregate.Should().NotBeNull();
        aggregate!.TotalRuns.Should().Be(2);
        aggregate.SuccessCount.Should().Be(1);
        aggregate.FailureCount.Should().Be(1);
        ((double)aggregate.SuccessCount / aggregate.TotalRuns).Should().BeApproximately(0.5, 0.001);
        aggregate.AvgDurationSec.Should().BeApproximately(60, 1);
    }
}
