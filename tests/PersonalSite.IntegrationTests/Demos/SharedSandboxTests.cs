namespace PersonalSite.IntegrationTests.Demos;

/// <summary>
/// There is one sandbox per demo in the whole database, so the test classes that change one share this collection: xUnit
/// runs them one after another.
/// </summary>
[CollectionDefinition(Name)]
public sealed class SharedSandboxTests
{
    public const string Name = "Demo sandboxes";
}
