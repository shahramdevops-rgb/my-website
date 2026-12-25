using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using PersonalSite.Application.Common.Abstractions;
using PersonalSite.Application.Search;
using PersonalSite.Infrastructure.Ai;
using PersonalSite.Infrastructure.Files;
using PersonalSite.Infrastructure.Frontend;
using PersonalSite.Infrastructure.Markdown;
using PersonalSite.Infrastructure.Persistence;
using PersonalSite.Infrastructure.Persistence.Interceptors;
using PersonalSite.Infrastructure.Persistence.Seed;
using PersonalSite.Infrastructure.Search;

namespace PersonalSite.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Registers Infrastructure implementations of Application interfaces (EF Core, files, email, markdown).
    /// Called once from the composition root (<c>Program.cs</c>).
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddPersistence();
        services.AddFileStorage();
        services.AddFrontendRevalidation();
        services.AddEmbeddings();
        services.AddContentIndex();

        // Stateless after construction (pipeline and sanitizer are configured once): one instance for the app.
        services.AddSingleton<IMarkdownRenderer, MarkdigRenderer>();

        return services;
    }

    private static void AddFileStorage(this IServiceCollection services)
    {
        services.AddOptions<FileStorageOptions>()
            .BindConfiguration(FileStorageOptions.SectionName)
            .Validate(options => !string.IsNullOrWhiteSpace(options.UploadsPath), "Media:UploadsPath is not set.")
            .ValidateOnStart();

        services.AddSingleton<IFileStorage, LocalFileStorage>();
    }

    private static void AddEmbeddings(this IServiceCollection services)
    {
        services.AddOptions<EmbeddingOptions>()
            .BindConfiguration(EmbeddingOptions.SectionName)
            .Validate(options => !string.IsNullOrWhiteSpace(options.ModelPath), "Ai:Embeddings:ModelPath is not set.")
            .ValidateOnStart();

        // Registered always, loaded by the first call: with every Ai.* flag off the model costs nothing.
        services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>, OnnxEmbeddingGenerator>();
    }

    private static void AddContentIndex(this IServiceCollection services)
    {
        services.AddScoped<IContentVectorSearch, PgvectorContentSearch>();
        services.AddHostedService<ContentIndexWorker>();
    }

    private static void AddFrontendRevalidation(this IServiceCollection services)
    {
        services.AddOptions<RevalidateOptions>()
            .BindConfiguration(RevalidateOptions.SectionName)
            .Validate(options => options.HasValidUrl(), "Revalidate:FrontendUrl must be an absolute http(s) URL.")
            .Validate(
                options => options.Secret.Length >= RevalidateOptions.SecretMinLength,
                $"Revalidate:Secret must have at least {RevalidateOptions.SecretMinLength} characters (openssl rand -hex 32).")
            .Validate(options => options.Timeout > TimeSpan.Zero, "Revalidate:Timeout must be positive.")
            .ValidateOnStart();

        services.AddSingleton<IFrontendRevalidator, HttpFrontendRevalidator>();
    }

    private static void AddPersistence(this IServiceCollection services)
    {
        // The connection string is read from IConfiguration when options are first resolved, not here,
        // so hosts that add configuration later (e.g. WebApplicationFactory in tests) still win.
        services.AddOptions<DatabaseOptions>()
            .Configure<IConfiguration>((options, configuration) =>
                options.ConnectionString = configuration.GetConnectionString(AppDbContext.ConnectionStringName) ?? string.Empty)
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.ConnectionString),
                $"ConnectionStrings:{AppDbContext.ConnectionStringName} is not set.")
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<AuditInterceptor>();

        services.AddDbContext<AppDbContext>((serviceProvider, options) => options
            .UseNpgsql(
                serviceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value.ConnectionString,
                npgsql => npgsql.UseVector())
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(serviceProvider.GetRequiredService<AuditInterceptor>()));

        // Same scoped instance whether a service asks for the interface or the concrete type.
        services.AddScoped<IAppDbContext>(serviceProvider => serviceProvider.GetRequiredService<AppDbContext>());

        // The single admin account (P5-T2). Both-or-neither is checked at web start; --migrate checks it when seeding.
        services.AddOptions<AdminSeedOptions>()
            .BindConfiguration(AdminSeedOptions.SectionName)
            .Validate(options => options.IsValid(), "Admin:Email and Admin:Password must be set together.")
            .ValidateOnStart();
        services.AddScoped<AdminSeeder>();

        // Readiness check: can we open a connection and run a query? Exposed at /health/ready.
        services.AddHealthChecks().AddDbContextCheck<AppDbContext>(name: "database");
    }
}
