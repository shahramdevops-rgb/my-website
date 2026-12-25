using Microsoft.EntityFrameworkCore;
using PersonalSite.Application.Assistant;
using PersonalSite.Infrastructure.Persistence;

namespace PersonalSite.Infrastructure.Assistant;

/// <summary>
/// The daily token budget in <c>assistant_usage</c>. SQL, because the first question of a day has to create the row and the
/// next ones add to it, in one statement: LINQ has no word for that. Interpolated values are sent as parameters.
/// </summary>
public sealed class AssistantBudget(AppDbContext db) : IAssistantBudget
{
    public async Task<bool> TryReserveAsync(DateOnly day, long tokens, long dailyBudget, CancellationToken ct)
    {
        // The WHERE below only guards an existing row; the first question of the day would always pass.
        if (tokens > dailyBudget)
        {
            return false;
        }

        // Check and claim are one statement. Two questions at the same moment: the second waits for the first one's row
        // lock and PostgreSQL then evaluates the WHERE on the new sum. No row changed = no room left.
        var changed = await db.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO assistant_usage AS usage (day, tokens, questions)
            VALUES ({day}, {tokens}, 1)
            ON CONFLICT (day) DO UPDATE
            SET tokens = usage.tokens + excluded.tokens, questions = usage.questions + 1
            WHERE usage.tokens + excluded.tokens <= {dailyBudget}
            """,
            ct);
        return changed == 1;
    }

    // A difference, not a new total: other answers change the same row in the meantime.
    public Task SettleAsync(DateOnly day, long reserved, long used, CancellationToken ct) =>
        db.AssistantUsage
            .Where(usage => usage.Day == day)
            .ExecuteUpdateAsync(set => set.SetProperty(usage => usage.Tokens, usage => usage.Tokens - reserved + used), ct);
}
