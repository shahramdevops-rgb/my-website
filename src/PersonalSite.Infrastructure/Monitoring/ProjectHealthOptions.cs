namespace PersonalSite.Infrastructure.Monitoring;

/// <summary>Section <c>ProjectHealth</c>: the live status monitor (P6-T8).</summary>
public sealed class ProjectHealthOptions
{
    public const string SectionName = "ProjectHealth";

    /// <summary>Off where the API has no way out to the internet: every check would fail and say nothing true.</summary>
    public bool Enabled { get; set; } = true;

    public TimeSpan Interval { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>How long one health URL may take to answer before it counts as down.</summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(5);
}
