namespace PersonalSite.Domain.Search;

/// <summary>What a <see cref="ContentChunk"/> was cut from. Posts join with the blog (P7).</summary>
public enum ContentOwnerType
{
    /// <summary>A page whose text ships with the code (About, Services, the résumé …); its key is its path.</summary>
    Page,

    /// <summary>A project from the database; its key is its id.</summary>
    Project,
}
