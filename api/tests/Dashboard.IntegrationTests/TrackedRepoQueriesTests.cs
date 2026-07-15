using Dashboard.Domain.Entities;
using Dashboard.Infrastructure.Db;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using Xunit;

namespace Dashboard.IntegrationTests;

public class TrackedRepoQueriesTests : IAsyncLifetime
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

    // Mirrors SetRepoTrackingEndpoint's upsert-by-repo-name logic.
    private async Task SetTrackingAsync(string repo, bool enabled, string? addedBy)
    {
        var existing = await _db.TrackedRepos.FirstOrDefaultAsync(r => r.Repo == repo);
        if (existing is null)
        {
            _db.TrackedRepos.Add(new TrackedRepo
            {
                Repo = repo, Enabled = enabled, AddedBy = addedBy, AddedAt = DateTimeOffset.UtcNow,
            });
        }
        else
        {
            existing.Enabled = enabled;
        }

        await _db.SaveChangesAsync();
    }

    [Fact]
    public async Task SetTracking_inserts_then_toggles_enabled_on_conflict()
    {
        await SetTrackingAsync("org/repo-a", enabled: true, addedBy: "alice");

        var all = await _db.TrackedRepos.ToListAsync();
        all.Should().ContainSingle(r => r.Repo == "org/repo-a" && r.Enabled && r.AddedBy == "alice");

        await SetTrackingAsync("org/repo-a", enabled: false, addedBy: "bob");

        var enabled = await _db.TrackedRepos.Where(r => r.Enabled).ToListAsync();
        enabled.Should().BeEmpty();

        var updated = (await _db.TrackedRepos.ToListAsync()).Single();
        updated.Enabled.Should().BeFalse();
    }
}
