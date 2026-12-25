using PersonalSite.Domain.Common;

namespace PersonalSite.Domain.Blog;

/// <summary>
/// A topic of posts in one language. The same topic in the other language is a row of its own with the same
/// <see cref="Slug"/>, which is how <c>/fa/blog/tag/{slug}</c> finds its English page.
/// </summary>
public sealed class Tag : Entity
{
    public const int NameMaxLength = 40;

    // For EF Core only: it sets the properties itself. Code creates tags through Create().
    private Tag()
    {
    }

    public Language Language { get; private set; }

    public Slug Slug { get; private set; } = null!;

    public string Name { get; private set; } = string.Empty;

    public static Tag Create(Language language, Slug slug, string name)
    {
        ArgumentNullException.ThrowIfNull(slug);
        return new Tag
        {
            Language = language,
            Slug = slug,
            Name = Guard.Text(name, NameMaxLength),
        };
    }

    /// <summary>Another name for the same topic, on all of its posts. The slug stays: it is the address of the tag's page.</summary>
    public void Rename(string name) => Name = Guard.Text(name, NameMaxLength);
}
