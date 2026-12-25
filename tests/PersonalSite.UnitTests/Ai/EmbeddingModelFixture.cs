using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PersonalSite.Infrastructure.Ai;

namespace PersonalSite.UnitTests.Ai;

/// <summary>
/// The real model, loaded once for all tests that need it. Its files are not in git: without them the tests fail with
/// the command that fetches them.
/// </summary>
public sealed class EmbeddingModelFixture : IDisposable
{
    internal static string RepositoryRoot { get; } = FindRepositoryRoot();

    internal static string ModelPath { get; } = Path.Combine(RepositoryRoot, "models", OnnxEmbeddingGenerator.ModelId);

    internal OnnxEmbeddingGenerator Generator { get; } = Create(ModelPath);

    public void Dispose() => Generator.Dispose();

    internal static OnnxEmbeddingGenerator Create(string modelPath) =>
        new(Options.Create(new EmbeddingOptions { ModelPath = modelPath }), NullLogger<OnnxEmbeddingGenerator>.Instance);

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "PersonalSite.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("PersonalSite.slnx not found above the test's directory.");
    }
}
