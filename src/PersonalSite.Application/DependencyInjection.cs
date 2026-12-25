using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.FeatureManagement;
using PersonalSite.Application.Admin;
using PersonalSite.Application.Assistant;
using PersonalSite.Application.Blog;
using PersonalSite.Application.Demos;
using PersonalSite.Application.Media;
using PersonalSite.Application.Projects;
using PersonalSite.Application.Resume;
using PersonalSite.Application.Search;
using PersonalSite.Application.Site;

namespace PersonalSite.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Registers Application-layer services (feature services, validators).
    /// Called once from the composition root (<c>Program.cs</c>).
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        // Flags come from the "FeatureManagement" configuration section (names: Features/FeatureFlags.cs).
        services.AddFeatureManagement();

        services.AddScoped<SiteInfoService>();
        services.AddScoped<AdminDashboardService>();
        services.AddScoped<MediaService>();

        // Validators hold only their rules (and the singleton résumé), so one instance each serves every request.
        services.AddSingleton<IValidator<CreateProjectCommand>, CreateProjectCommandValidator>();
        services.AddSingleton<IValidator<UpdateProjectCommand>, UpdateProjectCommandValidator>();
        services.AddSingleton<IValidator<ReorderProjectsCommand>, ReorderProjectsCommandValidator>();
        services.AddScoped<ProjectAdminService>();
        services.AddScoped<ProjectService>();
        services.AddScoped<ProjectHealthService>();

        services.AddSingleton<IValidator<CreatePostCommand>, CreatePostCommandValidator>();
        services.AddSingleton<IValidator<UpdatePostCommand>, UpdatePostCommandValidator>();
        services.AddScoped<PostAdminService>();

        services.AddScoped<DemoSandboxService>();
        services.AddScoped<CinemaService>();
        services.AddSingleton<GymFeed>();
        services.AddScoped<GymService>();

        // The Api fills ResumeContent from its content files; this validator runs on it at startup (ValidateOnStart).
        services.AddSingleton<IValidateOptions<ResumeContent>, ResumeContentValidator>();
        services.AddSingleton<ResumeService>();

        // The content index (P12-T2). The queue is the link between requests and the background worker: one for the app.
        services.AddSingleton<ContentIndexJobs>();
        services.AddScoped<IContentSource, PageContentSource>();
        services.AddScoped<IContentSource, ProjectContentSource>();
        services.AddScoped<ContentIndexer>();
        services.AddScoped<ContentIndexService>();
        services.AddScoped<AssistantService>();

        return services;
    }
}
