using PersonalSite.Domain.Common;

namespace PersonalSite.Domain.Blog;

/// <summary>
/// A blog post in one language (architecture.md §4). Its translations are separate rows that share
/// <see cref="TranslationGroup"/>. Markdown is what the admin edits, HTML the rendered and sanitized copy the public
/// sees; they are always set together so the copy never drifts from its source.
/// <para>
/// A draft may be incomplete. A post that is or was public has an excerpt, a text and a <see cref="PublishedAt"/>.
/// </para>
/// </summary>
public sealed class Post : Entity
{
    public const int TitleMaxLength = 120;
    public const int ExcerptMaxLength = 300;
    public const int TagsMaxCount = 10;

    // About what a search engine shows of a result before it cuts the text.
    public const int SeoTitleMaxLength = 70;
    public const int SeoDescriptionMaxLength = 160;

    private readonly List<Tag> _tags = [];

    // For EF Core only: it sets the properties itself. Code creates posts through Create().
    private Post()
    {
    }

    public Language Language { get; private set; }

    public Guid TranslationGroup { get; private set; }

    public Slug Slug { get; private set; } = null!;

    public string Title { get; private set; } = string.Empty;

    /// <summary>The card's text; empty only while the post is a draft.</summary>
    public string Excerpt { get; private set; } = string.Empty;

    public string BodyMarkdown { get; private set; } = string.Empty;

    public string BodyHtml { get; private set; } = string.Empty;

    /// <summary>0 while there are no words to read.</summary>
    public int ReadingMinutes { get; private set; }

    public Guid? CoverImageId { get; private set; }

    public PostStatus Status { get; private set; }

    public GrowthStage GrowthStage { get; private set; }

    /// <summary>
    /// When the post was first public. Taking it back and publishing it again keeps the date: readers and feeds have seen
    /// the post, so it doesn't return to the top as a new one.
    /// </summary>
    public DateTimeOffset? PublishedAt { get; private set; }

    /// <summary>For search results; without it they get the <see cref="Title"/>.</summary>
    public string? SeoTitle { get; private set; }

    /// <summary>For search results; without it they get the <see cref="Excerpt"/>.</summary>
    public string? SeoDescription { get; private set; }

    public bool AllowComments { get; private set; }

    /// <summary>In no order of its own: lists sort by name.</summary>
    public IReadOnlyCollection<Tag> Tags => _tags;

    /// <summary>Whether <see cref="Publish"/> would accept the post as it is.</summary>
    public bool IsComplete => HasText(Excerpt) && HasText(BodyMarkdown);

    /// <summary>
    /// Starts a draft: a <see cref="GrowthStage.Seedling"/> without text, open for comments. Pass the
    /// <paramref name="translationGroup"/> of an existing post to add its translation; omit it for a new post.
    /// </summary>
    public static Post Create(Language language, Slug slug, string title, string? excerpt = null, Guid? translationGroup = null)
    {
        ArgumentNullException.ThrowIfNull(slug);
        if (translationGroup == Guid.Empty)
        {
            throw new ArgumentException("An empty GUID is not a translation group.", nameof(translationGroup));
        }

        var post = new Post
        {
            Language = language,
            TranslationGroup = translationGroup ?? Guid.CreateVersion7(),
            Slug = slug,
            Status = PostStatus.Draft,
            GrowthStage = GrowthStage.Seedling,
            AllowComments = true,
        };
        post.UpdateDetails(title, excerpt);
        return post;
    }

    public void UpdateDetails(string title, string? excerpt)
    {
        var newTitle = Guard.Text(title, TitleMaxLength);
        var newExcerpt = Guard.OptionalText(excerpt, ExcerptMaxLength) ?? string.Empty;
        RequireUnlessDraft(newExcerpt, nameof(excerpt));

        Title = newTitle;
        Excerpt = newExcerpt;
    }

    public void ChangeSlug(Slug slug) => Slug = slug ?? throw new ArgumentNullException(nameof(slug));

    /// <summary>The three values of one rendering of the text (<c>IMarkdownRenderer</c>).</summary>
    public void SetBody(string markdown, string html, int readingMinutes)
    {
        ArgumentNullException.ThrowIfNull(markdown);
        ArgumentNullException.ThrowIfNull(html);
        ArgumentOutOfRangeException.ThrowIfNegative(readingMinutes);
        RequireUnlessDraft(markdown, nameof(markdown));

        BodyMarkdown = markdown;
        BodyHtml = html;
        ReadingMinutes = readingMinutes;
    }

    public void SetCoverImage(Guid? mediaFileId)
    {
        if (mediaFileId == Guid.Empty)
        {
            throw new ArgumentException("An empty GUID is not a media file.", nameof(mediaFileId));
        }

        CoverImageId = mediaFileId;
    }

    public void SetSeo(string? title, string? description)
    {
        var newTitle = Guard.OptionalText(title, SeoTitleMaxLength);
        var newDescription = Guard.OptionalText(description, SeoDescriptionMaxLength);

        SeoTitle = newTitle;
        SeoDescription = newDescription;
    }

    /// <summary>In any direction: a post that is out of date may well become a <see cref="GrowthStage.Budding"/> one again.</summary>
    public void SetGrowthStage(GrowthStage stage) => GrowthStage = stage;

    public void SetAllowComments(bool allow) => AllowComments = allow;

    /// <summary>
    /// Replaces the post's tags, keeping the first of a repeated one. Of a post read from the database the current tags have
    /// to be loaded (<c>Include</c>), or those that are missing from <paramref name="tags"/> would stay.
    /// </summary>
    public void SetTags(IEnumerable<Tag> tags)
    {
        ArgumentNullException.ThrowIfNull(tags);
        Tag[] distinct = [.. tags.DistinctBy(tag => tag.Slug)];
        if (distinct.FirstOrDefault(tag => tag.Language != Language) is { } foreign)
        {
            throw new ArgumentException($"The tag '{foreign.Slug}' is in another language than the post.", nameof(tags));
        }

        if (distinct.Length > TagsMaxCount)
        {
            throw new ArgumentException($"At most {TagsMaxCount} tags.", nameof(tags));
        }

        _tags.Clear();
        _tags.AddRange(distinct);
    }

    /// <summary>Makes a draft or an archived post public. Does nothing if it is already.</summary>
    /// <exception cref="InvalidOperationException">The post isn't complete (<see cref="IsComplete"/>).</exception>
    public void Publish(DateTimeOffset now)
    {
        if (!IsComplete)
        {
            throw new InvalidOperationException("A post without an excerpt or a text cannot be published.");
        }

        Status = PostStatus.Published;
        PublishedAt ??= now;
    }

    /// <summary>Back to a draft, from public or from the archive. Does nothing to a draft.</summary>
    public void Unpublish() => Status = PostStatus.Draft;

    /// <summary>Takes a public post off the site for good. Does nothing if it is archived already.</summary>
    /// <exception cref="InvalidOperationException">The post is a draft: one nobody needs any more is deleted.</exception>
    public void Archive()
    {
        if (Status == PostStatus.Draft)
        {
            throw new InvalidOperationException("A draft cannot be archived.");
        }

        Status = PostStatus.Archived;
    }

    private static bool HasText(string text) => !string.IsNullOrWhiteSpace(text);

    private void RequireUnlessDraft(string text, string paramName)
    {
        if (Status != PostStatus.Draft && !HasText(text))
        {
            throw new ArgumentException("Only a draft may go without it.", paramName);
        }
    }
}
