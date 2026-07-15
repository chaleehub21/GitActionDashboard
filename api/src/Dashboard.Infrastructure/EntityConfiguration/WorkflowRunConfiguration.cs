using Dashboard.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dashboard.Infrastructure.EntityConfiguration;

public class WorkflowRunConfiguration : IEntityTypeConfiguration<WorkflowRun>
{
    public void Configure(EntityTypeBuilder<WorkflowRun> entity)
    {
        entity.ToTable("workflow_runs");
        entity.HasKey(r => new { r.Id, r.RunAttempt });

        entity.Property(r => r.Id).HasColumnName("id");
        entity.Property(r => r.Repo).HasColumnName("repo");
        entity.Property(r => r.WorkflowName).HasColumnName("workflow_name");
        entity.Property(r => r.RunNumber).HasColumnName("run_number");
        entity.Property(r => r.RunAttempt).HasColumnName("run_attempt");
        entity.Property(r => r.Branch).HasColumnName("branch");
        entity.Property(r => r.CommitSha).HasColumnName("commit_sha");
        entity.Property(r => r.Actor).HasColumnName("actor");
        entity.Property(r => r.Event).HasColumnName("event");
        entity.Property(r => r.Status).HasColumnName("status");
        entity.Property(r => r.Conclusion).HasColumnName("conclusion");
        entity.Property(r => r.StartedAt).HasColumnName("started_at");
        entity.Property(r => r.CompletedAt).HasColumnName("completed_at");
        entity.Property(r => r.CreatedAt).HasColumnName("created_at");
        entity.Property(r => r.UpdatedAt).HasColumnName("updated_at");

        // duration_sec is GENERATED ALWAYS AS (...) STORED — DB-computed, never written by EF.
        entity.Property(r => r.DurationSec)
            .HasColumnName("duration_sec")
            .ValueGeneratedOnAddOrUpdate()
            .HasComputedColumnSql();

        entity.HasIndex(r => new { r.Repo, r.Status }).HasDatabaseName("idx_runs_repo_status");
        entity.HasIndex(r => r.CompletedAt).HasDatabaseName("idx_runs_completed");
    }
}
