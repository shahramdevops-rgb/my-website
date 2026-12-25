using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using PersonalSite.Infrastructure;
using PersonalSite.Infrastructure.Ai;
using PersonalSite.IntegrationTests.Infrastructure;

namespace PersonalSite.IntegrationTests.Assistant;

/// <summary>What <c>ValidateOnStart</c> says about the assistant's configuration before the app takes a request.</summary>
public sealed class ChatProviderStartupTests
{
    private const string _notSet = "The flag Ai.Chat is on, but Ai:Chat (Endpoint, ApiKey, Model) is not set.";

    [Fact]
    public void StartupValidation_FlagOnWithoutProvider_Fails() =>
        Validate(isFlagOn: true, apiKey: null).ShouldContain(_notSet);

    [Fact]
    public void StartupValidation_FlagOffWithoutProvider_Passes() =>
        Validate(isFlagOn: false, apiKey: null).ShouldBeEmpty();

    [Fact]
    public void StartupValidation_FlagOnWithProvider_Passes() =>
        Validate(isFlagOn: true, apiKey: "test-key").ShouldBeEmpty();

    private static List<string> Validate(bool isFlagOn, string? apiKey)
    {
        var isSet = apiKey is not null;
        using var provider = new ServiceCollection()
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Default"] = "Host=localhost",
                    ["Media:UploadsPath"] = "data/uploads",
                    ["Ai:Embeddings:ModelPath"] = "models/multilingual-e5-small",
                    ["Revalidate:FrontendUrl"] = "http://localhost:3000",
                    ["Revalidate:Secret"] = WebAppFactory.RevalidateSecret,
                    ["FeatureManagement:Ai.Chat"] = isFlagOn.ToString(),
                    [$"{ChatProviderOptions.SectionName}:{nameof(ChatProviderOptions.Endpoint)}"] = isSet ? "https://ai.example.test/v1" : null,
                    [$"{ChatProviderOptions.SectionName}:{nameof(ChatProviderOptions.ApiKey)}"] = apiKey,
                    [$"{ChatProviderOptions.SectionName}:{nameof(ChatProviderOptions.Model)}"] = isSet ? "some-model" : null,
                })
                .Build())
            .AddInfrastructure()
            .BuildServiceProvider();

        try
        {
            provider.GetRequiredService<IStartupValidator>().Validate();
            return [];
        }
        catch (OptionsValidationException exception)
        {
            return [.. exception.Failures];
        }
        // More than one options class is invalid.
        catch (AggregateException exception)
        {
            return [.. exception.InnerExceptions.OfType<OptionsValidationException>().SelectMany(inner => inner.Failures)];
        }
    }
}
