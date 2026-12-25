using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PersonalSite.Application.Features;
using PersonalSite.Infrastructure.Ai;
using PersonalSite.Infrastructure.Persistence;

namespace PersonalSite.IntegrationTests.Infrastructure;

/// <summary>
/// Runs the real app in memory (no network port), connected to its own PostgreSQL container.
/// Registered once per test assembly (see AssemblyInfo.cs): the container starts once, and only one host
/// is built per process, which Serilog's bootstrap logger in Program.cs requires (it can be frozen only once).
/// </summary>
public sealed class WebAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // Not "Development": tests should behave like production (no user-secrets, no developer exception page,
    // no auto-migrate at startup), so this fixture migrates the database itself.
    public const string TestEnvironment = "Testing";

    // Known values for tests that check configuration reaches the API. The flags are the opposite of the
    // appsettings.json defaults, so a passing test proves the value came from configuration.
    public const string SocialEmail = "test@example.com";
    public const string SocialGitHub = "https://github.com/example";
    public const string SocialTelegram = "https://t.me/example";
    public const bool NewsletterSignupEnabled = false;
    public const bool SemanticSearchEnabled = true;

    // Stands in for the compose network Caddy sits on (compose.prod.yaml pins 172.30.0.0/24).
    public const string TrustedProxyNetwork = "10.20.30.0/24";

    public const string RevalidateSecret = "integration-test-secret-0123456789abcdef";

    private readonly PostgresFixture _postgres = new();

    /// <summary>Receives the app's revalidation calls (P6-T6).</summary>
    public FakeFrontend Frontend { get; private set; } = null!;

    /// <summary>Writes the assistant's answers (P12-T8) in place of the outside model.</summary>
    public FakeChatClient Chat { get; } = new();

    /// <summary>Uploaded files of this test run; a fresh directory, deleted when the run ends.</summary>
    public string UploadsPath { get; } = Path.Combine(Path.GetTempPath(), $"personalsite-uploads-{Guid.NewGuid():N}");

    public async ValueTask InitializeAsync()
    {
        await _postgres.InitializeAsync();
        Frontend = await FakeFrontend.StartAsync();

        // Accessing Services builds and starts the host, after the container (and its connection string) exists.
        await Services.MigrateDatabaseAsync(TestContext.Current.CancellationToken);
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
        await Frontend.DisposeAsync();
        if (Directory.Exists(UploadsPath))
        {
            Directory.Delete(UploadsPath, recursive: true);
        }
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(TestEnvironment);

        // Added after the app's own sources (appsettings, env vars), so these values win.
        builder.ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                [$"ConnectionStrings:{AppDbContext.ConnectionStringName}"] = _postgres.ConnectionString,
                ["Serilog:MinimumLevel:Default"] = "Warning",
                ["Site:Social:Email"] = SocialEmail,
                ["Site:Social:GitHub"] = SocialGitHub,
                ["Site:Social:Telegram"] = SocialTelegram,
                [$"FeatureManagement:{FeatureFlags.NewsletterSignup}"] = NewsletterSignupEnabled.ToString(),
                [$"FeatureManagement:{FeatureFlags.AiSemanticSearch}"] = SemanticSearchEnabled.ToString(),
                [$"FeatureManagement:{FeatureFlags.AiChat}"] = "true",
                // Never called (Chat below takes its place), but the API doesn't start with the flag on and no provider.
                ["Ai:Chat:Endpoint"] = "https://ai.example.test/v1",
                ["Ai:Chat:ApiKey"] = "test-key",
                ["Ai:Chat:Model"] = FakeChatClient.Model,
                // The first flag above is one that needs the content index, so the background worker really indexes here.
                [$"{EmbeddingOptions.SectionName}:{nameof(EmbeddingOptions.ModelPath)}"] = ModelPath(),
                ["ReverseProxy:TrustedNetworks:0"] = TrustedProxyNetwork,
                ["Media:UploadsPath"] = UploadsPath,
                ["Revalidate:FrontendUrl"] = Frontend.Url,
                ["Revalidate:Secret"] = RevalidateSecret,
                // Tests save projects with health URLs; nothing here may call the internet. ProjectHealthMonitorTests run
                // rounds themselves, against a fake network.
                ["ProjectHealth:Enabled"] = "false",
                // The demo tests decide themselves when a sandbox is reset.
                ["Demos:NightlyResetEnabled"] = "false",
            }));

        builder.ConfigureTestServices(services => services.AddSingleton<IChatClient>(Chat));
    }

    /// <summary>The model's files at the root of the repository; not in git (models/README.md).</summary>
    private static string ModelPath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(directory.FullName, "PersonalSite.slnx")))
        {
            directory = directory.Parent ?? throw new InvalidOperationException("PersonalSite.slnx not found above the test's directory.");
        }

        return Path.Combine(directory.FullName, "models", "multilingual-e5-small");
    }
}
