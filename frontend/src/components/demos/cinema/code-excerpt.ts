import { type CodeExcerpt, excerpt } from "../code-excerpt";

/** The code that decides the race (P6-T11). */
export const codeExcerpts: readonly CodeExcerpt[] = [
  excerpt(
    "C#",
    "src/PersonalSite.Application/Demos/CinemaService.cs",
    `await using var transaction = await db.Database.BeginTransactionAsync(ct);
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
await transaction.CommitAsync(ct);`,
  ),
  excerpt(
    "SQL",
    "src/PersonalSite.Infrastructure/Persistence/AppDbContext.DemoLocks.cs",
    `SELECT seat.*
FROM demo.cinema_seats AS seat
WHERE (seat.row, seat.number) IN (SELECT * FROM unnest({rows}, {numbers}))
ORDER BY seat.row, seat.number
FOR UPDATE`,
  ),
];
