using Microsoft.EntityFrameworkCore;
using PersonalSite.Application.Common.Abstractions;

namespace PersonalSite.Application.Admin;

/// <summary>
/// Builds <see cref="AdminDashboardDto"/>. A count stays zero until its feature exists: posts (P7), comments (P8),
/// messages (P9), subscribers (P14) — each of those tasks replaces its zero with a real query. Projects: P6-T4.
/// </summary>
public sealed class AdminDashboardService(IAppDbContext db)
{
    public async Task<AdminDashboardDto> GetAsync(CancellationToken ct) =>
        new(Posts: 0, Projects: await db.Projects.CountAsync(ct), PendingComments: 0, UnreadMessages: 0, Subscribers: 0);
}
