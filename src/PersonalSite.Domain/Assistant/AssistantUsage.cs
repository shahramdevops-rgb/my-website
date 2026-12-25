namespace PersonalSite.Domain.Assistant;

/// <summary>
/// What the public assistant used of the outside model on one day (P12-T8). The daily budget is checked against it, so it
/// has to survive a restart: a counter in memory would start again at zero with every release.
/// </summary>
public sealed class AssistantUsage
{
    // EF Core creates it; the rows are written by the budget's own SQL, in one statement each.
    private AssistantUsage()
    {
    }

    /// <summary>The day in UTC.</summary>
    public DateOnly Day { get; private set; }

    /// <summary>Tokens in and out together, including what is reserved for answers that are being written.</summary>
    public long Tokens { get; private set; }

    /// <summary>Questions the model was asked.</summary>
    public int Questions { get; private set; }
}
