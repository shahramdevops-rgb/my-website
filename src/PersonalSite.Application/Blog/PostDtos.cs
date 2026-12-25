using PersonalSite.Domain.Blog;
using PersonalSite.Domain.Common;

namespace PersonalSite.Application.Blog;

/// <summary>
/// A tag of a post, in the post's language. The slug says which tag it is, so a slug that exists means that tag, and
/// another name for it renames it on all of its posts.
/// </summary>
public sealed record PostTagDto(string Slug, string Name);

/// <summary>A row of the admin's post list.</summary>
public sealed record PostListItemDto(
    Guid Id,
    Language Language,
    Guid TranslationGroup,
    string Slug,
    string Title,
    PostStatus Status,
    GrowthStage GrowthStage,
    DateTimeOffset? PublishedAt,
    DateTimeOffset UpdatedAt);

/// <summary>
/// Everything the admin's editor needs: the editable fields as <see cref="UpdatePostCommand"/> takes them, plus the status
/// and what the server derived (rendered HTML, reading time, cover URL, dates).
/// </summary>
public sealed record PostDetailsDto(
    Guid Id,
    Language Language,
    Guid TranslationGroup,
    string Slug,
    string Title,
    string Excerpt,
    string BodyMarkdown,
    string BodyHtml,
    int ReadingMinutes,
    PostStatus Status,
    GrowthStage GrowthStage,
    IReadOnlyList<PostTagDto> Tags,
    Guid? CoverImageId,
    string? CoverImageUrl,
    string? SeoTitle,
    string? SeoDescription,
    bool AllowComments,
    DateTimeOffset? PublishedAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
