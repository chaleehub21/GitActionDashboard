using Dashboard.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dashboard.Infrastructure.EntityConfiguration;

public class TrackedRepoConfiguration : IEntityTypeConfiguration<TrackedRepo>
{
    public void Configure(EntityTypeBuilder<TrackedRepo> entity)
    {
        entity.ToTable("tracked_repos");
        entity.HasKey(r => r.Repo);

        entity.Property(r => r.Repo).HasColumnName("repo");
        entity.Property(r => r.Enabled).HasColumnName("enabled");
        entity.Property(r => r.AddedBy).HasColumnName("added_by");
        entity.Property(r => r.AddedAt).HasColumnName("added_at");
    }
}
