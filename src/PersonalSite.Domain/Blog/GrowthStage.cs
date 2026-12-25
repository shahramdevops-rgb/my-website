namespace PersonalSite.Domain.Blog;

/// <summary>
/// How finished a post's thinking is, told to the reader openly: the blog is a digital garden, where a short note may be
/// published and grow later. Independent of <see cref="PostStatus"/>. Stored as a string.
/// </summary>
public enum GrowthStage
{
    /// <summary>A first note.</summary>
    Seedling,

    /// <summary>Worked on, still incomplete.</summary>
    Budding,

    /// <summary>Complete, and kept up to date.</summary>
    Evergreen,
}
