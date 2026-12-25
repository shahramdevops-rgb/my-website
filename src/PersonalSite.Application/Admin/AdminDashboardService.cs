using Microsoft.EntityFrameworkCore;
using PersonalSite.Application.Common.Abstractions;

namespace PersonalSite.Application.Admin;

/// <summary>
/// Builds <see cref="AdminDashboardDto"/>. A count stays zero until its feature exists: comments (P8), messages (P9),
/// subscribers (P14) — each of those tasks replaces its zero with a real query. Posts are counted in every status.
/// </summary>
public sealed class AdminDashboardService(IAppDbContext db)
{
    public async Task<AdminDashboardDto> GetAsync(CancellationToken ct) =>
        new(
            Posts: await db.Posts.CountAsync(ct),
            Projects: await db.Projects.CountAsync(ct),
            PendingComments: 0,
            UnreadMessages: 0,
            Subscribers: 0);
}
