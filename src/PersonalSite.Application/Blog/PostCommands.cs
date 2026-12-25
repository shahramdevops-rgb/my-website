using PersonalSite.Domain.Blog;
using PersonalSite.Domain.Common;

namespace PersonalSite.Application.Blog;

/// <summary>
/// The fields the admin edits on a post, the same for create and update. The status is not one of them: saving never
/// publishes anything (<see cref="ChangePostStatusCommand"/> does). <see cref="BodyMarkdown"/> is rendered to HTML on
/// save (ADR-005).
/// </summary>
public interface IPostFields
{
    string Slug { get; }

    string Title { get; }

    /// <summary>May be empty while the post is a draft, like the text.</summary>
    string Excerpt { get; }

    string BodyMarkdown { get; }

    GrowthStage GrowthStage { get; }

    /// <summary>All of the post's tags; one that doesn't exist yet is created (<see cref="PostTagDto"/>).</summary>
    IReadOnlyList<PostTagDto> Tags { get; }

    /// <summary>An uploaded image (<c>POST /api/admin/media</c>), or null for none.</summary>
    Guid? CoverImageId { get; }

    /// <summary>For search results; empty = the title.</summary>
    string? SeoTitle { get; }

    /// <summary>For search results; empty = the excerpt.</summary>
    string? SeoDescription { get; }

    bool AllowComments { get; }
}

/// <summary>
/// A new draft. Pass <paramref name="TranslationGroup"/> of an existing post to add its translation in
/// <paramref name="Language"/>; leave it null for a new post. Language and group never change afterwards.
/// </summary>
public sealed record CreatePostCommand(
    Language Language,
    Guid? TranslationGroup,
    string Slug,
    string Title,
    string Excerpt,
    string BodyMarkdown,
    GrowthStage GrowthStage,
    IReadOnlyList<PostTagDto> Tags,
    Guid? CoverImageId,
    string? SeoTitle,
    string? SeoDescription,
    bool AllowComments) : IPostFields;

/// <summary>Replaces every editable field of an existing post (a PUT: the form sends the whole post).</summary>
public sealed record UpdatePostCommand(
    string Slug,
    string Title,
    string Excerpt,
    string BodyMarkdown,
    GrowthStage GrowthStage,
    IReadOnlyList<PostTagDto> Tags,
    Guid? CoverImageId,
    string? SeoTitle,
    string? SeoDescription,
    bool AllowComments) : IPostFields;

/// <summary>
/// Publishes a post, takes it back to a draft or archives it. It names the wanted status, not a step, so sending it twice
/// does no harm.
/// </summary>
public sealed record ChangePostStatusCommand(PostStatus Status);

/// <summary>Which posts the admin's list shows; null = no restriction. <paramref name="Search"/> looks in the title.</summary>
public sealed record PostListFilter(Language? Language = null, PostStatus? Status = null, string? Search = null);
