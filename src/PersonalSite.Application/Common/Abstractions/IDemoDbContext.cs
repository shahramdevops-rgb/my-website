using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using PersonalSite.Application.Demos;
using PersonalSite.Domain.Demos;
using PersonalSite.Domain.Projects;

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

    /// <summary>For explicit transactions: several statements that count as one, and the locks below, which last as long.</summary>
    DatabaseFacade Database { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// The first step of every write in a demo: takes a shared lock on its sandbox. Visitors don't hinder each other with
    /// it, but a reset waits for them, and they wait for a reset, so nobody works in a half-emptied hall.
    /// </summary>
    Task ShareSandboxAsync(DemoKey key, CancellationToken cancellationToken);

    /// <summary>
    /// The seats at <paramref name="places"/>, as they are once nobody else is changing them, locked until the transaction
    /// ends. A place that doesn't exist is missing from the answer.
    /// </summary>
    Task<IReadOnlyList<CinemaSeat>> LockCinemaSeatsAsync(IReadOnlyList<SeatPlace> places, CancellationToken cancellationToken);

    /// <summary>
    /// Adds the visit unless the member is inside already or the locker is taken, also by a transaction that is not
    /// finished yet: that one is waited for. <see langword="false"/> means that nothing was added.
    /// </summary>
    Task<bool> TryAddCheckInAsync(GymCheckIn checkIn, CancellationToken cancellationToken);
}
