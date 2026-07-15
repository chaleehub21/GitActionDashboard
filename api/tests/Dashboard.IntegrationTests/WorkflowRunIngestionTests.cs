using Dashboard.Application.Shared.Webhooks;
using Dashboard.Domain.Entities;
using Dashboard.Infrastructure.Db;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using Xunit;

namespace Dashboard.IntegrationTests;

public class WorkflowRunIngestionTests : IAsyncLifetime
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
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    [Fact]
    public async Task UpsertAsync_is_idempotent_on_id_and_run_attempt()
    {
        await WorkflowRunIngestion.UpsertAsync(_db, new WorkflowRun
        {
            Id = 999, Repo = "Decomplica-Tech/actions-dashboard", WorkflowName = "CI",
            RunNumber = 1, RunAttempt = 1, Status = "in_progress",
        });

        await WorkflowRunIngestion.UpsertAsync(_db, new WorkflowRun
        {
            Id = 999, Repo = "Decomplica-Tech/actions-dashboard", WorkflowName = "CI",
            RunNumber = 1, RunAttempt = 1, Status = "completed", Conclusion = "success",
            CompletedAt = DateTimeOffset.UtcNow,
        });

        var rows = await _db.WorkflowRuns.Where(r => r.Id == 999).ToListAsync();
        rows.Should().HaveCount(1);
        rows[0].Status.Should().Be("completed");
        rows[0].Conclusion.Should().Be("success");
    }

    [Fact]
    public async Task UpsertAsync_returns_null_previous_status_for_a_brand_new_run()
    {
        var previousStatus = await WorkflowRunIngestion.UpsertAsync(_db, new WorkflowRun
        {
            Id = 2000, Repo = "Decomplica-Tech/actions-dashboard", WorkflowName = "CI",
            RunNumber = 1, RunAttempt = 1, Status = "in_progress",
        });

        previousStatus.Should().BeNull();
    }

    [Fact]
    public async Task UpsertAsync_returns_the_status_that_was_in_place_before_this_upsert()
    {
        await WorkflowRunIngestion.UpsertAsync(_db, new WorkflowRun
        {
            Id = 2001, Repo = "Decomplica-Tech/actions-dashboard", WorkflowName = "CI",
            RunNumber = 1, RunAttempt = 1, Status = "in_progress",
        });

        var previousStatus = await WorkflowRunIngestion.UpsertAsync(_db, new WorkflowRun
        {
            Id = 2001, Repo = "Decomplica-Tech/actions-dashboard", WorkflowName = "CI",
            RunNumber = 1, RunAttempt = 1, Status = "completed", Conclusion = "success",
        });

        previousStatus.Should().Be("in_progress");
    }

    [Fact]
    public async Task UpsertAsync_keeps_separate_rows_for_different_run_attempts()
    {
        await WorkflowRunIngestion.UpsertAsync(_db, new WorkflowRun
        {
            Id = 1000, Repo = "Decomplica-Tech/actions-dashboard", WorkflowName = "CI",
            RunNumber = 1, RunAttempt = 1, Status = "completed", Conclusion = "failure",
        });
        await WorkflowRunIngestion.UpsertAsync(_db, new WorkflowRun
        {
            Id = 1000, Repo = "Decomplica-Tech/actions-dashboard", WorkflowName = "CI",
            RunNumber = 1, RunAttempt = 2, Status = "completed", Conclusion = "success",
        });

        var count = await _db.WorkflowRuns.CountAsync(r => r.Id == 1000);
        count.Should().Be(2);
    }
}
