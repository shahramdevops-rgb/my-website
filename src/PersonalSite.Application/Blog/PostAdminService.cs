using FluentValidation;
using Microsoft.EntityFrameworkCore;
using PersonalSite.Application.Common.Abstractions;
using PersonalSite.Application.Common.Caching;
using PersonalSite.Application.Common.Paging;
using PersonalSite.Application.Common.Results;
using PersonalSite.Application.Media;
using PersonalSite.Domain.Blog;
using PersonalSite.Domain.Common;

namespace PersonalSite.Application.Blog;

/// <summary>
/// The admin's use cases for posts, in the order of <c>ProjectAdminService</c>: validate the input (field errors) → check
/// what needs the database → change the entity through its own methods → save once → tell the front-end what is out of date.
/// Saving and publishing are separate steps, so work on a draft can never put it on the site by accident.
/// </summary>
public sealed class PostAdminService(
    IAppDbContext db,
    IMarkdownRenderer markdown,
    IFrontendRevalidator frontend,
    TimeProvider clock,
    IValidator<CreatePostCommand> createValidator,
    IValidator<UpdatePostCommand> updateValidator)
{
    /// <summary>The posts of every status, the one worked on last first.</summary>
    public async Task<PagedList<PostListItemDto>> ListAsync(PostListFilter filter, PageRequest page, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(filter);
        ArgumentNullException.ThrowIfNull(page);

        var posts = db.Posts.AsNoTracking();
        if (filter.Language is { } language)
        {
            posts = posts.Where(post => post.Language == language);
        }

        if (filter.Status is { } status)
        {
            posts = posts.Where(post => post.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            // Lowercase on both sides: PostgreSQL compares letter by letter. EF escapes % and _ in the term.
            var term = filter.Search.Trim().ToLowerInvariant();
#pragma warning disable CA1304, CA1311, CA1862 // Never runs as C#: it becomes SQL's lower(), and EF knows only this overload.
            posts = posts.Where(post => post.Title.ToLower().Contains(term));
#pragma warning restore CA1304, CA1311, CA1862
        }

        var total = await posts.CountAsync(ct);
        var rows = await posts
            .OrderByDescending(post => post.UpdatedAt)
            .ThenByDescending(post => post.Id)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .Select(post => new
            {
                post.Id,
                post.Language,
                post.TranslationGroup,
                post.Slug,
                post.Title,
                post.Status,
                post.GrowthStage,
                post.PublishedAt,
                post.UpdatedAt,
            })
            .ToListAsync(ct);

        return new PagedList<PostListItemDto>(
            [.. rows.Select(row => new PostListItemDto(
                row.Id, row.Language, row.TranslationGroup, row.Slug.Value, row.Title, row.Status, row.GrowthStage, row.PublishedAt, row.UpdatedAt))],
            page.Page,
            page.PageSize,
            total);
    }

    public async Task<Result<PostDetailsDto>> GetAsync(Guid id, CancellationToken ct)
    {
        var row = await db.Posts
            .AsNoTracking()
            .Where(post => post.Id == id)
            .Select(post => new
            {
                Post = post,
                CoverKey = db.MediaFiles.Where(file => file.Id == post.CoverImageId).Select(file => file.StorageKey).FirstOrDefault(),
                Tags = post.Tags.OrderBy(tag => tag.Name).Select(tag => new { tag.Slug, tag.Name }).ToList(),
            })
            .SingleOrDefaultAsync(ct);

        return row is null
            ? PostErrors.NotFound
            : ToDetails(row.Post, row.CoverKey, [.. row.Tags.Select(tag => new PostTagDto(tag.Slug.Value, tag.Name))]);
    }

    /// <summary>Saves a new draft, or the translation of a post as one.</summary>
    public async Task<Result<PostDetailsDto>> CreateAsync(CreatePostCommand command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (await createValidator.ValidateAsync(command, ct) is { IsValid: false } validation)
        {
            return PostErrors.Invalid(validation);
        }

        var slug = Slug.Create(command.Slug);
        if (await SlugTakenAsync(command.Language, slug, exceptId: Guid.Empty, ct))
        {
            return PostErrors.SlugTaken;
        }

        if (command.TranslationGroup is { } group)
        {
            var languages = await db.Posts.Where(post => post.TranslationGroup == group).Select(post => post.Language).ToListAsync(ct);
            if (languages.Count == 0)
            {
                return PostErrors.TranslationGroupNotFound;
            }

            if (languages.Contains(command.Language))
            {
                return PostErrors.TranslationExists;
            }
        }

        if (!await db.IsCoverAllowedAsync(command.CoverImageId, ct))
        {
            return PostErrors.CoverNotFound;
        }

        var post = Post.Create(command.Language, slug, command.Title, command.Excerpt, command.TranslationGroup);
        Apply(post, command, slug, await UpsertTagsAsync(command.Language, command.Tags, ct));

        db.Posts.Add(post);
        await db.SaveChangesAsync(ct);
        await RevalidateAsync(post.Id);
        return await GetAsync(post.Id, ct);
    }

    /// <summary>Saves the post's fields; its status stays. A public post shows the change to its readers at once.</summary>
    public async Task<Result<PostDetailsDto>> UpdateAsync(Guid id, UpdatePostCommand command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);

        // Not found first: a missing post is a 404 whatever the body says. With its tags, which SetTags compares.
        var post = await db.Posts.Include(post => post.Tags).SingleOrDefaultAsync(post => post.Id == id, ct);
        if (post is null)
        {
            return PostErrors.NotFound;
        }

        var validation = await updateValidator.ValidateAsync(
            command,
            options =>
            {
                options.IncludeRulesNotInRuleSet();
                if (post.Status != PostStatus.Draft)
                {
                    options.IncludeRuleSets(PostFieldsValidator.NotDraft);
                }
            },
            ct);
        if (!validation.IsValid)
        {
            return PostErrors.Invalid(validation);
        }

        var slug = Slug.Create(command.Slug);
        if (await SlugTakenAsync(post.Language, slug, exceptId: post.Id, ct))
        {
            return PostErrors.SlugTaken;
        }

        if (!await db.IsCoverAllowedAsync(command.CoverImageId, ct))
        {
            return PostErrors.CoverNotFound;
        }

        Apply(post, command, slug, await UpsertTagsAsync(post.Language, command.Tags, ct));
        await db.SaveChangesAsync(ct);
        await RevalidateAsync(post.Id);
        return await GetAsync(post.Id, ct);
    }

    /// <summary>
    /// Publishes the post as it was last saved, takes it back to a draft, or archives it (architecture.md §4.1). Asking for
    /// the status it has already changes nothing.
    /// </summary>
    public async Task<Result<PostDetailsDto>> ChangeStatusAsync(Guid id, ChangePostStatusCommand command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);
        var post = await db.Posts.SingleOrDefaultAsync(post => post.Id == id, ct);
        if (post is null)
        {
            return PostErrors.NotFound;
        }

        switch (command.Status)
        {
            case PostStatus.Published when !post.IsComplete:
                return PostErrors.Incomplete(post);
            case PostStatus.Archived when post.Status == PostStatus.Draft:
                return PostErrors.DraftNotArchivable;
            case PostStatus.Published:
                post.Publish(clock.GetUtcNow());
                break;
            case PostStatus.Draft:
                post.Unpublish();
                break;
            case PostStatus.Archived:
                post.Archive();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(command), command.Status, "Not a post status.");
        }

        await db.SaveChangesAsync(ct);
        await RevalidateAsync(post.Id);
        return await GetAsync(post.Id, ct);
    }

    /// <summary>Deletes the post (its translations stay). Its tags and its images stay too: other posts may use them.</summary>
    public async Task<Result> DeleteAsync(Guid id, CancellationToken ct)
    {
        var deleted = await db.Posts.Where(post => post.Id == id).ExecuteDeleteAsync(ct);
        if (deleted == 0)
        {
            return PostErrors.NotFound;
        }

        await RevalidateAsync(id);
        return Result.Success;
    }

    // After every write, also of a draft: saving one can rename a tag that public posts have, and dropping the blog's
    // cached answers once too often costs a few queries.
    private Task RevalidateAsync(Guid id) => frontend.RevalidateAsync(CacheTags.Blog, CacheTags.Post(id));

    private void Apply(Post post, IPostFields fields, Slug slug, IReadOnlyList<Tag> tags)
    {
        var body = markdown.Render(fields.BodyMarkdown);

        post.ChangeSlug(slug);
        post.UpdateDetails(fields.Title, fields.Excerpt);
        post.SetBody(fields.BodyMarkdown, body.Html, body.ReadingMinutes);
        post.SetCoverImage(fields.CoverImageId);
        post.SetSeo(fields.SeoTitle, fields.SeoDescription);
        post.SetGrowthStage(fields.GrowthStage);
        post.SetAllowComments(fields.AllowComments);
        post.SetTags(tags);
    }

    /// <summary>
    /// The tags with these slugs in one language: those that exist, renamed if the name differs, and new ones for the rest.
    /// Nothing is written yet; the caller saves them together with the post, or neither.
    /// </summary>
    private async Task<IReadOnlyList<Tag>> UpsertTagsAsync(Language language, IReadOnlyList<PostTagDto> wanted, CancellationToken ct)
    {
        List<Slug> slugs = [.. wanted.Select(tag => Slug.Create(tag.Slug))];
        var existing = await db.Tags.Where(tag => tag.Language == language && slugs.Contains(tag.Slug)).ToDictionaryAsync(tag => tag.Slug, ct);

        var tags = new List<Tag>(wanted.Count);
        foreach (var (slug, name) in slugs.Zip(wanted, (slug, tag) => (slug, tag.Name)))
        {
            if (existing.TryGetValue(slug, out var tag))
            {
                tag.Rename(name);
            }
            else
            {
                tag = Tag.Create(language, slug, name);
                db.Tags.Add(tag);
            }

            tags.Add(tag);
        }

        return tags;
    }

    // A friendly answer for the usual case. Two saves racing for one slug still can't both win: the unique index
    // (language, slug) refuses the second, which then fails as an unexpected error (one admin makes that unlikely).
    private Task<bool> SlugTakenAsync(Language language, Slug slug, Guid exceptId, CancellationToken ct) =>
        db.Posts.AnyAsync(post => post.Language == language && post.Slug == slug && post.Id != exceptId, ct);

    private static PostDetailsDto ToDetails(Post post, string? coverKey, IReadOnlyList<PostTagDto> tags) => new(
        post.Id,
        post.Language,
        post.TranslationGroup,
        post.Slug.Value,
        post.Title,
        post.Excerpt,
        post.BodyMarkdown,
        post.BodyHtml,
        post.ReadingMinutes,
        post.Status,
        post.GrowthStage,
        tags,
        post.CoverImageId,
        coverKey is null ? null : MediaService.UrlPrefix + coverKey,
        post.SeoTitle,
        post.SeoDescription,
        post.AllowComments,
        post.PublishedAt,
        post.CreatedAt,
        post.UpdatedAt);
}
