using PersonalSite.Domain.Projects;

namespace PersonalSite.Domain.Demos;

/// <summary>
/// One live demo's shared playground (ADR-027): everybody who opens the demo works on the same rows. This record only
/// says when they were last put back to their starting state; there is exactly one per <see cref="DemoKey"/>.
/// </summary>
public sealed class DemoSandbox
{
    // EF Core creates it; the rows come with the migration.
    private DemoSandbox()
    {
    }

    public DemoKey Key { get; private set; }

    /// <summary><see langword="null"/> until the first reset, which also fills the sandbox for the first time.</summary>
    public DateTimeOffset? LastResetAt { get; private set; }
}
