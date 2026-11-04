using Microsoft.Extensions.Options;
using PersonalSite.Domain.Common;

namespace PersonalSite.Application.Resume;

/// <summary>Serves the structured résumé (ADR-013). In memory: the files are read once, at startup.</summary>
public sealed class ResumeService(IOptions<ResumeContent> content)
{
    public ResumeProfile Get(Language language) => content.Value.Get(language);

    /// <summary>
    /// Whether <paramref name="id"/> is one of the résumé's technologies (<c>techStack</c> or <c>alsoUsed</c>).
    /// The ids are the same in both languages (checked at startup), so either profile answers.
    /// </summary>
    public bool IsTechId(string id)
    {
        var profile = Get(Language.En);
        return profile.TechStack.Any(tech => tech.Id == id) || profile.AlsoUsed.Any(tech => tech.Id == id);
    }
}
