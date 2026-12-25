using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PersonalSite.Domain.Assistant;

namespace PersonalSite.Infrastructure.Persistence.Configurations;

/// <summary>Table <c>assistant_usage</c> (architecture.md §4): one row per day on which somebody asked.</summary>
internal sealed class AssistantUsageConfiguration : IEntityTypeConfiguration<AssistantUsage>
{
    public void Configure(EntityTypeBuilder<AssistantUsage> builder)
    {
        builder.ToTable("assistant_usage", table =>
            table.HasCheckConstraint("ck_assistant_usage_not_negative", "tokens >= 0 AND questions >= 0"));
        builder.HasKey(usage => usage.Day);
    }
}
