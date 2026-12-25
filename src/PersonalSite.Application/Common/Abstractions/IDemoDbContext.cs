using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using PersonalSite.Domain.Demos;

namespace PersonalSite.Application.Common.Abstractions;

/// <summary>
/// The live demos' side of the database (ADR-027). The same <c>AppDbContext</c> as <see cref="IAppDbContext"/>, seen
/// through another window: a content service has no demo table to query by mistake, and a demo can't reach content.
/// </summary>
public interface IDemoDbContext
{
    DbSet<DemoSandbox> DemoSandboxes { get; }

    DbSet<CinemaSeat> CinemaSeats { get; }

    DbSet<GymMember> GymMembers { get; }

    DbSet<GymLocker> GymLockers { get; }

    DbSet<GymCheckIn> GymCheckIns { get; }

    /// <summary>For explicit transactions: a reset is several statements that count as one.</summary>
    DatabaseFacade Database { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
