using Microsoft.EntityFrameworkCore;
using PersonalSite.Application.Demos;
using PersonalSite.Domain.Demos;
using PersonalSite.Domain.Projects;

namespace PersonalSite.Infrastructure.Persistence;

// The demos' row locks. LINQ has no word for them, so this is SQL; interpolated values are sent as parameters. A lock
// lasts until its transaction ends, whichever way.
public sealed partial class AppDbContext
{
    public async Task ShareSandboxAsync(DemoKey key, CancellationToken cancellationToken) =>
        await DemoSandboxes
            .FromSql($"SELECT * FROM demo.sandboxes WHERE key = {key.ToString()} FOR SHARE")
            .AsNoTracking()
            .LoadAsync(cancellationToken);

    public async Task<IReadOnlyList<CinemaSeat>> LockCinemaSeatsAsync(IReadOnlyList<SeatPlace> places, CancellationToken cancellationToken)
    {
        int[] rows = [.. places.Select(place => place.Row)];
        int[] numbers = [.. places.Select(place => place.Number)];

        // ORDER BY is what prevents a deadlock. If one visitor locked A then B while another locked B then A, each would
        // wait for the other for ever (PostgreSQL would kill one of them after a second). In one order for everybody,
        // the second visitor waits at the first shared seat and holds nothing the first one needs.
        return await CinemaSeats
            .FromSql($"""
                SELECT seat.*
                FROM demo.cinema_seats AS seat
                WHERE (seat.row, seat.number) IN (SELECT * FROM unnest({rows}, {numbers}))
                ORDER BY seat.row, seat.number
                FOR UPDATE
                """)
            .ToListAsync(cancellationToken);
    }
}
