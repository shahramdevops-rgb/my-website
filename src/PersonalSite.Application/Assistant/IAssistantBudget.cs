namespace PersonalSite.Application.Assistant;

/// <summary>
/// The tokens the assistant may use per day. What an answer costs is known only at its end, so its most is reserved
/// before and corrected after; otherwise ten questions at the same moment would all see the same free budget.
/// </summary>
public interface IAssistantBudget
{
    /// <summary>Takes <paramref name="tokens"/> from the day's budget, or nothing if they don't fit in any more.</summary>
    Task<bool> TryReserveAsync(DateOnly day, long tokens, long dailyBudget, CancellationToken ct);

    /// <summary>Replaces a reservation by what was really used. One that is never settled stays: too careful, not too costly.</summary>
    Task SettleAsync(DateOnly day, long reserved, long used, CancellationToken ct);
}
