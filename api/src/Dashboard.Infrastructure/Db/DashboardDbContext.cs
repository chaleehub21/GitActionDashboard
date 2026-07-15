using Dashboard.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dashboard.Infrastructure.Db;

/// <summary>
/// Database-first EF Core context: the schema in Migrations/001_init.sql is the source of truth
/// (applied by MigrationRunner), this context only maps to it — no EF Core migrations are used.
/// </summary>
public class DashboardDbContext(DbContextOptions<DashboardDbContext> options) : DbContext(options)
{
    public DbSet<WorkflowRun> WorkflowRuns => Set<WorkflowRun>();
    public DbSet<TrackedRepo> TrackedRepos => Set<TrackedRepo>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DashboardDbContext).Assembly);
    }
}
