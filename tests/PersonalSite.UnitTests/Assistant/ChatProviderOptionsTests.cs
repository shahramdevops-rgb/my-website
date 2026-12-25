using PersonalSite.Infrastructure.Ai;

namespace PersonalSite.UnitTests.Assistant;

public sealed class ChatProviderOptionsTests
{
    [Theory]
    [InlineData(null, "", "", true, false)]
    [InlineData("https://ai.example.test/v1", "key", "model", true, true)]
    [InlineData("http://localhost:9000/v1", "key", "model", true, true)]
    [InlineData("http://ai.example.test/v1", "key", "model", false, true)]
    [InlineData("/v1", "key", "model", false, true)]
    [InlineData("https://ai.example.test/v1", "", "model", false, false)]
    [InlineData(null, "key", "", false, false)]
    public void IsValid_AllOrNothingAndTheKeyOnlyOverHttps(string? endpoint, string key, string model, bool isValid, bool isConfigured)
    {
        var options = new ChatProviderOptions
        {
            Endpoint = endpoint is null ? null : new Uri(endpoint, UriKind.RelativeOrAbsolute),
            ApiKey = key,
            Model = model,
        };

        options.IsValid().ShouldBe(isValid);
        options.IsConfigured.ShouldBe(isConfigured);
    }
}
