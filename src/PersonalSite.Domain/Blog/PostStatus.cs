namespace PersonalSite.Domain.Blog;

/// <summary>
/// Who can read a post; only a <see cref="Published"/> one is public. Stored as a string (rules.md §5), so the order here
/// can change safely.
/// </summary>
public enum PostStatus
{
    /// <summary>Being written, or taken back to be rewritten.</summary>
    Draft,

    Published,

    /// <summary>Was public once and is taken off the site for good, but kept in the admin.</summary>
    Archived,
}
