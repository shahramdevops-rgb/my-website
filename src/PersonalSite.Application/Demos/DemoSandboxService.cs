using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PersonalSite.Application.Common.Abstractions;
using PersonalSite.Application.Common.Results;
using PersonalSite.Domain.Projects;

namespace PersonalSite.Application.Demos;

/// <summary>
/// Puts the live demos back to their starting state (P6-T10): when a visitor asks for it, and once a night. Both are
/// the same question with another limit: "was the last reset before …?"
/// </summary>
public sealed class DemoSandboxService(IDemoDbContext db, GymFeed gymFeed, IOptions<DemoOptions> options, TimeProvider clock)
{
    /// <summary>A visitor's reset; refused while the last one, whoever asked for it, is younger than the cooldown.</summary>
    public async Task<Result<DemoResetDto>> ResetAsync(DemoKey key, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var cooldown = options.Value.ResetCooldown;

        return await TryResetAsync(key, lastResetUntil: now - cooldown, now, ct)
            ? new DemoResetDto(now, now + cooldown)
            : DemoErrors.ResetCooldown;
    }

    /// <summary>
    /// Resets the demos whose last reset belongs to an earlier day, or that were never filled. Asking "is it due?" instead
    /// of "is it 04:00 now?" means a night during which the API was down is caught up at the next start.
    /// </summary>
    /// <returns>The demos that were reset; none, on most calls.</returns>
    public async Task<IReadOnlyList<DemoKey>> ResetDueAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var dayStart = DayStart(now);

        List<DemoKey> reset = [];
        foreach (var key in Enum.GetValues<DemoKey>())
        {
            if (await TryResetAsync(key, lastResetUntil: dayStart, now, ct))
            {
                reset.Add(key);
            }
        }

        return reset;
    }

    /// <summary>The latest nightly reset time that has passed.</summary>
    private DateTimeOffset DayStart(DateTimeOffset now)
    {
        var today = new DateTimeOffset(DateOnly.FromDateTime(now.UtcDateTime), options.Value.NightlyResetUtc, TimeSpan.Zero);
        return today <= now ? today : today.AddDays(-1);
    }

    private async Task<bool> TryResetAsync(DemoKey key, DateTimeOffset lastResetUntil, DateTimeOffset now, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        // The check and the claim are one statement, so two resets at the same moment can't both pass: the second UPDATE
        // waits for the first one's row lock, then PostgreSQL evaluates the WHERE again on the new value and finds nothing.
        // Reading first and writing after would let both read the old time. The lock is held until the commit below; a
        // demo's own writes take it too (shared), so nobody buys a seat in a hall that is being emptied (ShareSandboxAsync).
        var claimed = await db.DemoSandboxes
            .Where(sandbox => sandbox.Key == key && (sandbox.LastResetAt == null || sandbox.LastResetAt <= lastResetUntil))
            .ExecuteUpdateAsync(set => set.SetProperty(sandbox => sandbox.LastResetAt, now), ct);
        if (claimed == 0)
        {
            return false;
        }

        // A failure in here rolls the claim back as well: a half-filled demo never counts as reset.
        await DemoSeeder.RefillAsync(db, key, now, ct);
        await transaction.CommitAsync(ct);

        if (key == DemoKey.Gym)
        {
            gymFeed.Publish();
        }

        return true;
    }
}
