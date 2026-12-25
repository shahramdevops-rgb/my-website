using Microsoft.EntityFrameworkCore;
using PersonalSite.Application.Common.Abstractions;

namespace PersonalSite.Application.Media;

/// <summary>Questions about uploaded files that several features ask.</summary>
internal static class MediaQueries
{
    /// <summary>
    /// Whether an item may have this cover: none is fine, otherwise it must be an uploaded image (a media file with
    /// dimensions).
    /// </summary>
    public static async Task<bool> IsCoverAllowedAsync(this IAppDbContext db, Guid? mediaFileId, CancellationToken ct) =>
        mediaFileId is not { } id || await db.MediaFiles.AnyAsync(file => file.Id == id && file.Width != null, ct);
}
