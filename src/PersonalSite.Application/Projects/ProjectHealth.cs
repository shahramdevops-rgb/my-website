namespace PersonalSite.Application.Projects;

public enum ProjectHealthState
{
    /// <summary>Not checked, or our side could not check: says nothing about the project.</summary>
    Unknown,

    /// <summary>The health URL answered 2xx in time.</summary>
    Up,

    /// <summary>It answered something else, refused the connection or took too long.</summary>
    Down,
}

/// <summary>One look at a health URL.</summary>
public sealed record ProjectHealthCheck(ProjectHealthState State, DateTimeOffset CheckedAt);

/// <summary>
/// A project's live status for visitors. Never the health URL itself. <c>CheckedAt</c> is <c>null</c> until the first
/// check: a state without a time would claim more than we measured (ADR-018).
/// </summary>
public sealed record ProjectHealthDto(string Slug, ProjectHealthState State, DateTimeOffset? CheckedAt);
