import { type CodeExcerpt, excerpt } from "../code-excerpt";

/** The loop behind the live stream, and the guard against giving one locker away twice (P6-T12). */
export const codeExcerpts: readonly CodeExcerpt[] = [
  excerpt(
    "C#",
    "src/PersonalSite.Application/Demos/GymService.cs",
    `while (!ended.IsCancellationRequested)
{
    // Taken before the read: a change that arrives while we read ends the wait at once, instead of being missed.
    var change = feed.NextChange;
    yield return await GetAsync(ct);

    // A change, the heartbeat or the end; which of them it was doesn't matter.
    await change.WaitAsync(Heartbeat, clock, ended.Token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
}`,
  ),
  excerpt(
    "C#",
    "src/PersonalSite.Infrastructure/Persistence/Configurations/DemoConfigurations.cs",
    `builder.HasIndex(checkIn => checkIn.MemberNumber).IsUnique().HasFilter(_isInside);
builder.HasIndex(checkIn => checkIn.LockerNumber).IsUnique().HasFilter(_isInside);`,
  ),
  excerpt(
    "SQL",
    "src/PersonalSite.Infrastructure/Persistence/AppDbContext.DemoLocks.cs",
    `INSERT INTO demo.gym_checkins (id, member_number, locker_number, checked_in_at)
VALUES ({checkIn.Id}, {checkIn.MemberNumber}, {checkIn.LockerNumber}, {checkIn.CheckedInAt})
ON CONFLICT DO NOTHING`,
  ),
];
