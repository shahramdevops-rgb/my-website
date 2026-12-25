using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using PersonalSite.Application.Common.Abstractions;
using PersonalSite.Application.Common.Results;
using PersonalSite.Domain.Demos;
using PersonalSite.Domain.Projects;

namespace PersonalSite.Application.Demos;

/// <summary>
/// The gym demo (P6-T12): a front desk that all visitors share. They give a member a locker or check one out, and everybody
/// who watches sees it at once.
/// </summary>
/// <remarks>
/// The guard is neither a row lock, as in <see cref="CinemaService"/>, nor a version, but two unique indexes. A free locker
/// has no row to lock ("nobody has it" is the absence of one), and an index can also refuse a row that is only just being
/// written by somebody else. The code asks the database to insert and believes its answer.
/// </remarks>
public sealed class GymService(IDemoDbContext db, GymFeed feed, TimeProvider clock)
{
    /// <summary>The latest arrivals and departures in a <see cref="GymDto"/>.</summary>
    public const int MovementCount = 24;

    /// <summary>
    /// The longest silence of <see cref="WatchAsync"/>. Sending something now and then keeps proxies from closing a
    /// connection they think is dead, and it is how the API notices a browser that has gone without saying so.
    /// </summary>
    public static readonly TimeSpan Heartbeat = TimeSpan.FromSeconds(25);

    public async Task<GymDto> GetAsync(CancellationToken ct)
    {
        var takenAt = clock.GetUtcNow();
        var members = await db.GymMembers.AsNoTracking()
            .OrderBy(member => member.Number)
            .Select(member => new GymMemberDto(member.Number, member.NameFa, member.NameEn))
            .ToListAsync(ct);
        var lockers = await db.GymLockers.AsNoTracking()
            .OrderBy(locker => locker.Number)
            .Select(locker => locker.Number)
            .ToListAsync(ct);

        // One statement, so all three parts show the same moment. Three queries could each see another one, and the
        // counts of the movements, which are worked out backwards from who is inside now, would be wrong.
        var visits = await db.GymCheckIns.AsNoTracking()
            .Where(visit => visit.CheckedOutAt == null)
            .Union(db.GymCheckIns.OrderByDescending(visit => visit.CheckedInAt).Take(MovementCount))
            .Union(db.GymCheckIns.Where(visit => visit.CheckedOutAt != null).OrderByDescending(visit => visit.CheckedOutAt).Take(MovementCount))
            .ToListAsync(ct);

        var open = visits.Where(visit => visit.CheckedOutAt is null).ToDictionary(visit => visit.LockerNumber);
        return new GymDto(
            takenAt,
            members,
            [.. lockers.Select(number => new GymLockerDto(
                number, open.TryGetValue(number, out var visit) ? new GymVisitDto(visit.Id, visit.MemberNumber) : null))],
            LatestMovements(visits, MovementCount));
    }

    /// <summary>
    /// The gym now, and again after every change, until the visitor leaves (<paramref name="ct"/>) or the app is
    /// <paramref name="stopping"/>.
    /// </summary>
    public async IAsyncEnumerable<GymDto> WatchAsync(CancellationToken stopping, [EnumeratorCancellation] CancellationToken ct)
    {
        using var ended = CancellationTokenSource.CreateLinkedTokenSource(stopping, ct);
        feed.Enter();
        try
        {
            // This part is shown on the demo's page: code-excerpt.ts holds a copy, and a front-end test keeps the two equal.
            while (!ended.IsCancellationRequested)
            {
                // Taken before the read: a change that arrives while we read ends the wait at once, instead of being missed.
                var change = feed.NextChange;
                yield return await GetAsync(ct);

                // A change, the heartbeat or the end; which of them it was doesn't matter.
                await change.WaitAsync(Heartbeat, clock, ended.Token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }
        }
        finally
        {
            feed.Leave();
        }
    }

    /// <summary>Lets a member in and gives them the locker. One of two who want the same locker, or the same member, gets it.</summary>
    public async Task<Result<GymDto>> CheckInAsync(int memberNumber, int lockerNumber, CancellationToken ct)
    {
        await using (var transaction = await db.Database.BeginTransactionAsync(ct))
        {
            await db.ShareSandboxAsync(DemoKey.Gym, ct);
            if (!await db.GymMembers.AnyAsync(member => member.Number == memberNumber, ct)
                || !await db.GymLockers.AnyAsync(locker => locker.Number == lockerNumber, ct))
            {
                return DemoErrors.UnknownMemberOrLocker;
            }

            if (!await db.TryAddCheckInAsync(new GymCheckIn(memberNumber, lockerNumber, clock.GetUtcNow()), ct))
            {
                // Only for the message: the decision has been made. Whoever won is committed by now, so this sees them.
                return await db.GymCheckIns.AnyAsync(visit => visit.MemberNumber == memberNumber && visit.CheckedOutAt == null, ct)
                    ? DemoErrors.MemberInside
                    : DemoErrors.LockerTaken;
            }

            await transaction.CommitAsync(ct);
        }

        feed.Publish();
        return await GetAsync(ct);
    }

    /// <summary>
    /// Ends a visit. By the visit's id, not by the locker's number: that may have a new guest by now, whom nobody meant to
    /// send home. A visit that is over already, or gone after a reset, is no error: what was asked for is the case.
    /// </summary>
    public async Task<GymDto> CheckOutAsync(Guid visitId, CancellationToken ct)
    {
        await using (var transaction = await db.Database.BeginTransactionAsync(ct))
        {
            await db.ShareSandboxAsync(DemoKey.Gym, ct);
            var now = clock.GetUtcNow();
            await db.GymCheckIns
                .Where(visit => visit.Id == visitId && visit.CheckedOutAt == null)
                .ExecuteUpdateAsync(set => set.SetProperty(visit => visit.CheckedOutAt, now), ct);
            await transaction.CommitAsync(ct);
        }

        feed.Publish();
        return await GetAsync(ct);
    }

    /// <summary>
    /// The last <paramref name="count"/> arrivals and departures, oldest first. How many were inside after each of them is
    /// counted backwards from now: take the newest one back, and you have the number after the one before it. So
    /// <paramref name="visits"/> must have everybody who is inside, and the latest arrivals and departures without a gap.
    /// </summary>
    internal static IReadOnlyList<GymMovementDto> LatestMovements(IReadOnlyCollection<GymCheckIn> visits, int count)
    {
        var inside = visits.Count(visit => visit.CheckedOutAt is null);

        List<GymMovementDto> movements = [];
        foreach (var movement in visits
            .SelectMany(MovementsOf)
            // Of two at the same instant the arrival came first: nobody leaves before they came.
            .OrderByDescending(movement => movement.At)
            .ThenByDescending(movement => movement.Kind)
            .ThenByDescending(movement => movement.VisitId)
            .Take(count))
        {
            movements.Add(movement with { Inside = inside });
            inside -= movement.Kind == GymMovementKind.In ? 1 : -1;
        }

        movements.Reverse();
        return movements;
    }

    private static IEnumerable<GymMovementDto> MovementsOf(GymCheckIn visit)
    {
        yield return new GymMovementDto(visit.Id, GymMovementKind.In, visit.MemberNumber, visit.LockerNumber, visit.CheckedInAt, Inside: 0);
        if (visit.CheckedOutAt is { } left)
        {
            yield return new GymMovementDto(visit.Id, GymMovementKind.Out, visit.MemberNumber, visit.LockerNumber, left, Inside: 0);
        }
    }
}
