namespace PersonalSite.Application.Common.Caching;

/// <summary>
/// Names of the data the front-end keeps in its cache. A service that changes public content names the tags it
/// affects; the front-end drops every cached answer carrying one of them. The same names are in
/// <c>frontend/src/lib/api/cache-tags.ts</c>, which refuses a tag it doesn't know, so a typo shows up in the log.
/// </summary>
public static class CacheTags
{
    /// <summary>Every answer that lists posts or links to one.</summary>
    public const string Blog = "blog";

    /// <summary>Every answer that lists projects or links to one (a translation is a link too).</summary>
    public const string Projects = "projects";

    public static string Post(Guid id) => $"post:{id}";

    public static string Project(Guid id) => $"project:{id}";
}
