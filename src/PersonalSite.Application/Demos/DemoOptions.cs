namespace PersonalSite.Application.Demos;

/// <summary>Section <c>Demos</c>: the live demos' sandboxes (P6-T10).</summary>
public sealed class DemoOptions
{
    public const string SectionName = "Demos";

    /// <summary>Whether the API resets the sandboxes by itself, which is also what fills them the first time.</summary>
    public bool NightlyResetEnabled { get; set; } = true;

    /// <summary>When a new demo day starts, in UTC: 00:30 is 04:00 in Tehran, when hardly anybody is playing.</summary>
    public TimeOnly NightlyResetUtc { get; set; } = new(0, 30);

    /// <summary>
    /// How often the API looks whether a reset is due. Also how late the nightly one may be, and how soon a failed one
    /// is tried again.
    /// </summary>
    public TimeSpan CheckInterval { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// The least time between a reset and the next one a visitor asks for. The sandbox is shared, so without it one
    /// visitor could keep wiping what the others are doing.
    /// </summary>
    public TimeSpan ResetCooldown { get; set; } = TimeSpan.FromMinutes(1);
}
