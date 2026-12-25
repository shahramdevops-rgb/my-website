using PersonalSite.Application.Resume;

namespace PersonalSite.Api.Configuration;

/// <summary>
/// Reads the structured résumé (ADR-013) from <c>Content/resume.{fa,en}.json</c> into <see cref="ResumeContent"/>. Registered
/// as options with <c>ValidateOnStart</c>: the files are read and checked once, when the app starts, and any problem stops
/// it with a message naming the file and the field.
/// </summary>
public static class ResumeContentLoader
{
    public static IServiceCollection AddResumeContent(this IServiceCollection services)
    {
        services.AddOptions<ResumeContent>()
            .Configure<IHostEnvironment>((content, environment) =>
            {
                content.Fa = ContentFiles.Read<ResumeProfile>(environment, "resume", "fa");
                content.En = ContentFiles.Read<ResumeProfile>(environment, "resume", "en");
            })
            .ValidateOnStart();

        return services;
    }
}
