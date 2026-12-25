using PersonalSite.Application.Common.Results;

namespace PersonalSite.Application.Demos;

/// <summary>Expected failures of the live demos. The codes are part of the API contract.</summary>
public static class DemoErrors
{
    /// <summary>
    /// A conflict (409), not "too many requests" (429): the demo was just reset, perhaps by somebody else, and this
    /// visitor did nothing too often.
    /// </summary>
    public static readonly Error ResetCooldown = new(
        "demo.reset_cooldown", "This demo was reset a moment ago; try again shortly.", ErrorKind.Conflict);
}
