using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PersonalSite.Domain.Blog;
using PersonalSite.Domain.Common;
using PersonalSite.Domain.Media;
using PersonalSite.Infrastructure.Persistence.Conversions;

namespace PersonalSite.Infrastructure.Persistence.Configurations;

/// <summary>
/// Tables <c>posts</c> and <c>post_tags</c> (architecture.md §4). The same choices as for projects (ProjectConfiguration):
/// lengths from the entity's constants, check constraints as the last guard behind the domain's rules.
/// </summary>
internal sealed class PostConfiguration : IEntityTypeConfiguration<Post>
{
    // Longest names are "Published" and "Evergreen"; room for a longer one later without a column change.
    private const int _enumMaxLength = 20;

    public void Configure(EntityTypeBuilder<Post> builder)
    {
        builder.ToTable(table =>
        {
            // The public list sorts by this date: a public post without one would be at a random place.
            table.HasCheckConstraint("ck_posts_published_at", "status = 'Draft' OR published_at IS NOT NULL");
            table.HasCheckConstraint("ck_posts_reading_minutes", "reading_minutes >= 0");
        });

        // UUID v7 made in code (Entity), never by the database.
        builder.Property(post => post.Id).ValueGeneratedNever();

        builder.Property(post => post.Language).HasConversion<LanguageConverter>().HasMaxLength(LanguageConverter.MaxLength);
        builder.Property(post => post.Slug).HasConversion<SlugConverter>().HasMaxLength(Slug.MaxLength);
        builder.Property(post => post.Title).HasMaxLength(Post.TitleMaxLength);
        builder.Property(post => post.Excerpt).HasMaxLength(Post.ExcerptMaxLength);
        builder.Property(post => post.SeoTitle).HasMaxLength(Post.SeoTitleMaxLength);
        builder.Property(post => post.SeoDescription).HasMaxLength(Post.SeoDescriptionMaxLength);

        // Bodies have no limit (rules.md §7): text columns.
        builder.Property(post => post.BodyMarkdown);
        builder.Property(post => post.BodyHtml);

        builder.Property(post => post.Status).HasConversion<string>().HasMaxLength(_enumMaxLength);
        builder.Property(post => post.GrowthStage).HasConversion<string>().HasMaxLength(_enumMaxLength);

        // A media file in use as a cover cannot be deleted: the admin replaces the cover first.
        builder.HasOne<MediaFile>()
            .WithMany()
            .HasForeignKey(post => post.CoverImageId)
            .OnDelete(DeleteBehavior.Restrict);

        // The join table has no class: nobody asks for a pair of ids. Deleting a post takes its pairs along; a tag in use
        // cannot be deleted, because its page would disappear and nobody would have decided that.
        // The key starts with the post (its tags), the index is for the other way round (a tag's posts).
        builder.HasMany(post => post.Tags)
            .WithMany()
            .UsingEntity(
                "PostTag",
                tag => tag.HasOne(typeof(Tag)).WithMany().HasForeignKey("TagId").OnDelete(DeleteBehavior.Restrict),
                post => post.HasOne(typeof(Post)).WithMany().HasForeignKey("PostId").OnDelete(DeleteBehavior.Cascade),
                pair =>
                {
                    pair.ToTable("post_tags");
                    pair.HasKey("PostId", "TagId");
                    pair.HasIndex("TagId");
                });

        // The public URL /{lang}/blog/{slug}: one post per slug in each language, the same slug may be reused by its
        // translation.
        builder.HasIndex(post => new { post.Language, post.Slug }).IsUnique();

        // One row per language in a translation group; also serves "find this post's translations" (hreflang).
        builder.HasIndex(post => new { post.TranslationGroup, post.Language }).IsUnique();

        // The public list, newest first: WHERE language = @lang AND status = 'Published' ORDER BY published_at DESC.
        // Partial: it holds public posts only. PostgreSQL reads an index backwards just as well, so no DESC here.
        builder.HasIndex(post => new { post.Language, post.PublishedAt }).HasFilter("status = 'Published'");
    }
}
