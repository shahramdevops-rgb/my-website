using Microsoft.EntityFrameworkCore;
using PersonalSite.Application.Common.Abstractions;
using PersonalSite.Application.Common.Results;
using PersonalSite.Domain.Demos;
using PersonalSite.Domain.Projects;

namespace PersonalSite.Application.Demos;

/// <summary>
/// The cinema demo (P6-T11): pick seats, which holds them for a few minutes, then buy them. However many visitors want one
/// seat at the same moment, exactly one gets it.
/// </summary>
/// <remarks>
/// Guarded by row locks (pessimistic), not by a version column (optimistic). Two buyers of one seat are the normal case
/// here, not an accident: with a lock the second waits a few milliseconds, then reads the truth and gets a plain "taken".
/// With a version its save would fail with an exception, to be caught, read again and explained. A lock also makes several
/// seats all-or-nothing. It would be the wrong tool if a person's thinking time fell inside the transaction; here that
/// time is the hold, which is data, not a lock.
/// </remarks>
public sealed class CinemaService(IDemoDbContext db, TimeProvider clock)
{
    /// <summary>The most seats one visitor may hold, and buy at once: nobody empties the hall for the others.</summary>
    public const int MaxSeats = 6;

    public static readonly TimeSpan HoldDuration = TimeSpan.FromMinutes(3);

    public async Task<CinemaHallDto> GetHallAsync(string visitorId, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var seats = await db.CinemaSeats.AsNoTracking()
            .OrderBy(seat => seat.Row)
            .ThenBy(seat => seat.Number)
            .ToListAsync(ct);

        var firstEnd = seats.Where(seat => seat.IsHeldBy(visitorId, now)).Min(seat => seat.HeldUntil);

        return new CinemaHallDto(
            [.. seats.Select(seat => new CinemaSeatDto(seat.Row, seat.Number, StateFor(seat, visitorId, now), seat.Price))],
            firstEnd is { } end ? (int)Math.Ceiling((end - now).TotalSeconds) : null,
            MaxSeats);
    }

    /// <summary>Holds a seat for this visitor. Holding it again starts its time anew.</summary>
    public async Task<Result<CinemaHallDto>> HoldAsync(string visitorId, SeatPlace place, CancellationToken ct)
    {
        await using (var transaction = await db.Database.BeginTransactionAsync(ct))
        {
            await db.ShareSandboxAsync(DemoKey.Cinema, ct);
            if (await db.LockCinemaSeatsAsync([place], ct) is not [var seat])
            {
                return DemoErrors.SeatNotFound;
            }

            var now = clock.GetUtcNow();
            if (!seat.IsAvailableTo(visitorId, now))
            {
                return DemoErrors.SeatTaken;
            }

            var others = await db.CinemaSeats.CountAsync(
                other => other.VisitorId == visitorId
                    && other.Status == CinemaSeatStatus.Held
                    && other.HeldUntil > now
                    && !(other.Row == place.Row && other.Number == place.Number),
                ct);
            if (others >= MaxSeats)
            {
                return DemoErrors.TooManySeats;
            }

            seat.Hold(visitorId, now, HoldDuration);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }

        return await GetHallAsync(visitorId, ct);
    }

    /// <summary>Gives a held seat back. A seat that isn't this visitor's to give back stays as it is; that is no error.</summary>
    public async Task<Result<CinemaHallDto>> ReleaseAsync(string visitorId, SeatPlace place, CancellationToken ct)
    {
        await using (var transaction = await db.Database.BeginTransactionAsync(ct))
        {
            await db.ShareSandboxAsync(DemoKey.Cinema, ct);
            if (await db.LockCinemaSeatsAsync([place], ct) is not [var seat])
            {
                return DemoErrors.SeatNotFound;
            }

            seat.Release(visitorId);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }

        return await GetHallAsync(visitorId, ct);
    }

    /// <summary>
    /// Buys all of <paramref name="places"/> or none. A free seat may be bought without holding it first; a seat that is
    /// sold already is taken, also when the same visitor sends the same purchase twice.
    /// </summary>
    public async Task<Result<CinemaPurchaseDto>> BuyAsync(string visitorId, IReadOnlyList<SeatPlace>? places, CancellationToken ct)
    {
        if (places is not { Count: > 0 and <= MaxSeats } || places.Distinct().Count() != places.Count)
        {
            return DemoErrors.InvalidSeats;
        }

        // This part is shown on the demo's page: code-excerpt.ts holds a copy, and a front-end test keeps the two equal.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.ShareSandboxAsync(DemoKey.Cinema, ct);

        // SELECT … FOR UPDATE: a second buyer of the same seat waits here until the first one is done.
        var seats = await db.LockCinemaSeatsAsync(places, ct);
        if (seats.Count < places.Count)
        {
            return DemoErrors.SeatNotFound;
        }

        var now = clock.GetUtcNow();
        if (seats.Any(seat => !seat.IsAvailableTo(visitorId, now)))
        {
            return DemoErrors.SeatTaken;
        }

        foreach (var seat in seats)
        {
            seat.Buy(visitorId, now);
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return new CinemaPurchaseDto(places, seats.Sum(seat => seat.Price));
    }

    private static CinemaSeatState StateFor(CinemaSeat seat, string visitorId, DateTimeOffset now) => seat switch
    {
        { Status: CinemaSeatStatus.Sold } => seat.VisitorId == visitorId ? CinemaSeatState.Bought : CinemaSeatState.Sold,
        _ when seat.IsHeld(now) => seat.VisitorId == visitorId ? CinemaSeatState.Yours : CinemaSeatState.Held,
        _ => CinemaSeatState.Free,
    };
}
