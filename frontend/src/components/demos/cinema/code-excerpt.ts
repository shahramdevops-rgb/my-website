// The code that decides the race, as the demo shows it (P6-T11). Copies of the real thing: code-excerpt.test.ts fails
// when a line here is no longer in the file named with it. (P11's X-Ray mode will extract such parts at build time.)

const repository = "https://github.com/shahramdevops-rgb/my-website/blob/main";

export type CodeExcerpt = { language: "C#" | "SQL"; file: string; url: string; code: string };

function excerpt(language: CodeExcerpt["language"], file: string, code: string): CodeExcerpt {
  return { language, file, url: `${repository}/${file}`, code };
}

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
