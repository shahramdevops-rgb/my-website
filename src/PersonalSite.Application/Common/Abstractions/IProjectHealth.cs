using PersonalSite.Application.Projects;

namespace PersonalSite.Application.Common.Abstractions;

/// <summary>What the monitor last saw at each project's health URL (P6-T8). Kept in memory, never in the database.</summary>
public interface IProjectHealth
{
    /// <summary>The latest check of <paramref name="healthUrl"/>, or <c>null</c> when it was never checked.</summary>
    ProjectHealthCheck? Find(string healthUrl);
}
