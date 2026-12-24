using PersonalSite.Application.Common.Abstractions;
using PersonalSite.Application.Projects;

namespace PersonalSite.Infrastructure.Monitoring;

/// <summary>
/// The latest round of checks. The monitor writes it and requests read it at the same time, without a lock: a round is
/// never changed once published, only replaced as a whole. Replacing also forgets URLs no project has any more.
/// </summary>
public sealed class ProjectHealthStore : IProjectHealth
{
    // volatile: a request on another thread sees the new round at once, never a half-built one.
    private volatile IReadOnlyDictionary<string, ProjectHealthCheck> _latest = new Dictionary<string, ProjectHealthCheck>();

    public ProjectHealthCheck? Find(string healthUrl) => _latest.GetValueOrDefault(healthUrl);

    public void Publish(IReadOnlyDictionary<string, ProjectHealthCheck> round) => _latest = round;
}
