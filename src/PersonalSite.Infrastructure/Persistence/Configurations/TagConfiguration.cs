using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PersonalSite.Domain.Blog;
using PersonalSite.Domain.Common;
using PersonalSite.Infrastructure.Persistence.Conversions;

namespace PersonalSite.Infrastructure.Persistence.Configurations;

/// <summary>Table <c>tags</c> (architecture.md §4). Which posts have a tag is in <c>post_tags</c> (PostConfiguration).</summary>
internal sealed class TagConfiguration : IEntityTypeConfiguration<Tag>
{
    public void Configure(EntityTypeBuilder<Tag> builder)
    {
        builder.Property(tag => tag.Id).ValueGeneratedNever();

        builder.Property(tag => tag.Language).HasConversion<LanguageConverter>().HasMaxLength(LanguageConverter.MaxLength);
        builder.Property(tag => tag.Slug).HasConversion<SlugConverter>().HasMaxLength(Slug.MaxLength);
        builder.Property(tag => tag.Name).HasMaxLength(Tag.NameMaxLength);

        // The public URL /{lang}/blog/tag/{slug}.
        builder.HasIndex(tag => new { tag.Language, tag.Slug }).IsUnique();
    }
}
