namespace PersonalSite.Application.Common.Abstractions;

/// <summary>
/// Tells the front-end which cached data is out of date, after the change is saved. Awaited by the caller, so when
/// the admin's save returns, the next visitor already gets the new content.
/// </summary>
public interface IFrontendRevalidator
{
    /// <summary>
    /// Drops everything cached under <paramref name="tags"/> (<see cref="Caching.CacheTags"/>). Never throws when the
    /// front-end can't be reached: the content is saved, and a cached answer also expires on its own.
    /// No CancellationToken, on purpose: the change is already committed, so an admin who closes the tab right after
    /// saving must not leave the public site with the old page. The implementation has its own short timeout.
    /// </summary>
    Task RevalidateAsync(params IReadOnlyCollection<string> tags);
}
