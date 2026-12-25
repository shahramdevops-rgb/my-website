using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using PersonalSite.Application.Assistant;
using PersonalSite.Application.Common.Abstractions;
using PersonalSite.Application.Demos;
using PersonalSite.Application.Features;
using PersonalSite.Application.Search;
using PersonalSite.Infrastructure.Ai;
using PersonalSite.Infrastructure.Assistant;
using PersonalSite.Infrastructure.Demos;
using PersonalSite.Infrastructure.Files;
using PersonalSite.Infrastructure.Frontend;
using PersonalSite.Infrastructure.Markdown;
using PersonalSite.Infrastructure.Monitoring;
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
        services.AddProjectHealthMonitor();
        services.AddDemoReset();
        services.AddEmbeddings();
        services.AddContentIndex();
        services.AddAssistant();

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

    private static void AddAssistant(this IServiceCollection services)
    {
        services.AddOptions<AssistantOptions>()
            .BindConfiguration(AssistantOptions.SectionName)
            .Validate(options => options.DailyTokenBudget >= 0, "Ai:Assistant:DailyTokenBudget must not be negative.")
            .Validate(options => options.MaxAnswerTokens > 0, "Ai:Assistant:MaxAnswerTokens must be positive.")
            .Validate(options => options.Timeout > TimeSpan.Zero, "Ai:Assistant:Timeout must be positive.")
            .ValidateOnStart();

        services.AddOptions<ChatProviderOptions>()
            .BindConfiguration(ChatProviderOptions.SectionName)
            .Validate(options => options.IsValid(), "Ai:Chat: Endpoint (https), ApiKey and Model must be set together.")
            // Better a release that doesn't start than an assistant that tells every visitor it is out of order.
            .Validate<IConfiguration>(
                (options, configuration) => options.IsConfigured || !configuration.GetValue<bool>($"FeatureManagement:{FeatureFlags.AiChat}"),
                "The flag Ai.Chat is on, but Ai:Chat (Endpoint, ApiKey, Model) is not set.")
            .ValidateOnStart();

        // Made for many requests at a time; it keeps the connections to the provider open between them.
        services.AddSingleton(serviceProvider =>
            OpenAiChatClientFactory.Create(serviceProvider.GetRequiredService<IOptions<ChatProviderOptions>>().Value));
        services.AddScoped<IAssistantBudget, AssistantBudget>();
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

    private static void AddProjectHealthMonitor(this IServiceCollection services)
    {
        services.AddOptions<ProjectHealthOptions>()
            .BindConfiguration(ProjectHealthOptions.SectionName)
            .Validate(options => options.Interval >= TimeSpan.FromSeconds(10), "ProjectHealth:Interval must be at least 10 seconds.")
            .Validate(options => options.Timeout > TimeSpan.Zero, "ProjectHealth:Timeout must be positive.")
            .ValidateOnStart();

        // One store behind two types: the monitor publishes to it, ProjectHealthService only reads.
        services.AddSingleton<ProjectHealthStore>();
        services.AddSingleton<IProjectHealth>(serviceProvider => serviceProvider.GetRequiredService<ProjectHealthStore>());

        services.AddHttpClient(ProjectHealthMonitor.HttpClientName, (serviceProvider, client) =>
            {
                client.Timeout = serviceProvider.GetRequiredService<IOptions<ProjectHealthOptions>>().Value.Timeout;
                client.DefaultRequestHeaders.UserAgent.ParseAdd("PersonalSite-HealthCheck");
            })
            // Its loggers write every URL, four lines per check; the monitor logs what matters, without the path.
            .RemoveAllLoggers()
            // A health URL answers itself. A redirect (to a login or an error page that says 200) must not count as up.
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false });
        services.AddHostedService<ProjectHealthMonitor>();
    }

    private static void AddDemoReset(this IServiceCollection services)
    {
        services.AddOptions<DemoOptions>()
            .BindConfiguration(DemoOptions.SectionName)
            .Validate(options => options.CheckInterval >= TimeSpan.FromSeconds(10), "Demos:CheckInterval must be at least 10 seconds.")
            .Validate(options => options.ResetCooldown >= TimeSpan.Zero, "Demos:ResetCooldown must not be negative.")
            .ValidateOnStart();

        services.AddHostedService<DemoResetJob>();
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

        // Same scoped instance whether a service asks for one of the interfaces or the concrete type.
        services.AddScoped<IAppDbContext>(serviceProvider => serviceProvider.GetRequiredService<AppDbContext>());
        services.AddScoped<IDemoDbContext>(serviceProvider => serviceProvider.GetRequiredService<AppDbContext>());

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
