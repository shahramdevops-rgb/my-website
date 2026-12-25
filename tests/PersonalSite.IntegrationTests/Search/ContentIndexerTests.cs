using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using PersonalSite.Application.Search;
using PersonalSite.Domain.Common;
using PersonalSite.Domain.Search;
using PersonalSite.Infrastructure.Persistence;
using PersonalSite.Infrastructure.Persistence.Interceptors;
using PersonalSite.Infrastructure.Search;
using PersonalSite.IntegrationTests.Infrastructure;

namespace PersonalSite.IntegrationTests.Search;

/// <summary>
/// The indexer and the vector search on a PostgreSQL of their own, because "everything" means every chunk in the
/// database. The model is a stand-in that counts: here it matters what gets embedded, not how well.
/// </summary>
public sealed class ContentIndexerTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>, IAsyncLifetime
{
    private readonly CountingGenerator _model = new("multilingual-e5-small");
    private readonly FakeSource _source = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await using var db = NewContext();
        await db.Database.MigrateAsync(Ct);
        await db.ContentChunks.ExecuteDeleteAsync(Ct);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Run_NewDocument_StoresItsPassagesInOrderWithTheirSource()
    {
        _source.Documents = [Document("/about", Language.Fa, ("داستان", "از مدار تا ابر."), (null, "متن دوم."))];

        await RunAsync();

        var chunks = await ChunksAsync();
        chunks.Select(chunk => (chunk.OwnerKey, chunk.Language, chunk.ChunkIndex, chunk.Title, chunk.Heading, chunk.Path, chunk.Text)).ShouldBe(
        [
            ("/about", Language.Fa, 0, "Title", "داستان", "/about", "از مدار تا ابر."),
            ("/about", Language.Fa, 1, "Title", null, "/about", "متن دوم."),
        ]);
        chunks.ShouldAllBe(chunk => chunk.Model == "multilingual-e5-small" && chunk.Embedding.Length == 384);
    }

    [Fact]
    public async Task Run_NothingChanged_DoesNotUseTheModel()
    {
        _source.Documents = [Document("/about", Language.En, ("Story", "From circuits to cloud."))];
        await RunAsync();
        var before = await ChunksAsync();
        _model.Embedded.Clear();

        await RunAsync();

        _model.Embedded.ShouldBeEmpty();
        (await ChunksAsync()).Select(chunk => chunk.Id).ShouldBe(before.Select(chunk => chunk.Id));
    }

    [Fact]
    public async Task Run_OneDocumentChanged_EmbedsOnlyThatOne()
    {
        _source.Documents = [Document("/about", Language.En, (null, "One.")), Document("/services", Language.En, (null, "Two."), (null, "Three."))];
        await RunAsync();
        _model.Embedded.Clear();

        _source.Documents = [Document("/about", Language.En, (null, "One.")), Document("/services", Language.En, (null, "New."))];
        await RunAsync();

        _model.Embedded.ShouldBe(["Title\nNew."]);
        (await ChunksAsync()).Select(chunk => chunk.Text).ShouldBe(["One.", "New."]);
    }

    [Fact]
    public async Task Run_DocumentGoneInOneLanguage_RemovesOnlyThatOne()
    {
        _source.Documents = [Document("/about", Language.En, (null, "One.")), Document("/about", Language.Fa, (null, "یک."))];
        await RunAsync();

        _source.Documents = [Document("/about", Language.Fa, (null, "یک."))];
        await RunAsync();

        (await ChunksAsync()).ShouldHaveSingleItem().Language.ShouldBe(Language.Fa);
    }

    [Fact]
    public async Task Run_RebuildOrAnotherModel_EmbedsEverythingAgain()
    {
        _source.Documents = [Document("/about", Language.En, (null, "One."))];
        await RunAsync();
        _model.Embedded.Clear();

        await RunAsync(ContentIndexJob.Everything(rebuild: true));
        _model.Embedded.Count.ShouldBe(1);

        await RunAsync(model: new CountingGenerator("another-model"));
        (await ChunksAsync()).ShouldHaveSingleItem().Model.ShouldBe("another-model");
    }

    [Fact]
    public async Task Run_ModelFails_KeepsWhatIsStored()
    {
        _source.Documents = [Document("/about", Language.En, (null, "Old."))];
        await RunAsync();
        _source.Documents = [Document("/about", Language.En, (null, "New."))];
        _model.Fails = true;

        await Should.ThrowAsync<InvalidOperationException>(() => RunAsync());

        (await ChunksAsync()).ShouldHaveSingleItem().Text.ShouldBe("Old.");
    }

    [Fact]
    public async Task FindNearest_ManyChunks_BestFirstInOneLanguageAndOneModel()
    {
        await using (var db = NewContext())
        {
            db.ContentChunks.AddRange(
                Chunk("far", Language.En, Direction(0, 1)),
                Chunk("nearest", Language.En, Direction(1, 0)),
                Chunk("near", Language.En, Direction(4, 3)),
                Chunk("other language", Language.Fa, Direction(1, 0)),
                Chunk("other model", Language.En, Direction(1, 0), model: "another-model"));
            await db.SaveChangesAsync(Ct);
        }

        await using var context = NewContext();
        var found = await new PgvectorContentSearch(context).FindNearestAsync(Direction(1, 0), Language.En, count: 2, Ct);

        found.Select(match => match.Text).ShouldBe(["nearest", "near"]);
        found[0].Similarity.ShouldBe(1, 0.0001);
        found[1].Similarity.ShouldBe(0.8, 0.0001);
    }

    [Fact]
    public async Task FindNearest_Query_CanUseTheVectorIndex()
    {
        var random = new Random(1);
        await using (var db = NewContext())
        {
            db.ContentChunks.AddRange(Enumerable.Range(0, 300).Select(i =>
                Chunk($"chunk {i}", Language.En, Direction((float)random.NextDouble(), (float)random.NextDouble()))));
            await db.SaveChangesAsync(Ct);
        }

        var captured = new CapturingInterceptor();
        await using var context = NewContext(captured);
        await new PgvectorContentSearch(context).FindNearestAsync(Direction(1, 0), Language.En, count: 5, Ct);

        // An operator that doesn't match the index's operator class gives the same rows and no error, only slower. For 300
        // rows PostgreSQL rightly reads and sorts them all, so sorting is ruled out: only the index delivers them in order.
        (await ExplainAsync(captured.Command.ShouldNotBeNull())).ShouldContain("ix_content_embeddings_embedding");
    }

    private async Task<string> ExplainAsync(NpgsqlCommand query)
    {
        await using var context = NewContext();
        await context.Database.OpenConnectionAsync(Ct);
        await context.Database.ExecuteSqlRawAsync("ANALYZE content_embeddings; SET enable_sort = off;", Ct);

        query.Connection = (NpgsqlConnection)context.Database.GetDbConnection();
        query.CommandText = "EXPLAIN " + query.CommandText;
        var plan = new List<string>();
        await using var reader = await query.ExecuteReaderAsync(Ct);
        while (await reader.ReadAsync(Ct))
        {
            plan.Add(reader.GetString(0));
        }

        return string.Join('\n', plan);
    }

    private async Task RunAsync(ContentIndexJob? job = null, CountingGenerator? model = null)
    {
        await using var db = NewContext();
        await new ContentIndexer(db, [_source], model ?? _model, NullLogger<ContentIndexer>.Instance)
            .RunAsync(job ?? ContentIndexJob.Everything(rebuild: false), Ct);
    }

    private async Task<List<ContentChunk>> ChunksAsync()
    {
        await using var db = NewContext();
        return await db.ContentChunks.AsNoTracking()
            .OrderBy(chunk => chunk.OwnerKey).ThenBy(chunk => chunk.Language).ThenBy(chunk => chunk.ChunkIndex)
            .ToListAsync(Ct);
    }

    private AppDbContext NewContext(params IInterceptor[] interceptors) => new(
        new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(postgres.ConnectionString, npgsql => npgsql.UseVector())
            .UseSnakeCaseNamingConvention()
            .AddInterceptors([new AuditInterceptor(TimeProvider.System), .. interceptors])
            .Options);

    private static ContentDocument Document(string path, Language language, params (string? Heading, string Text)[] sections) =>
        new(ContentOwnerType.Page, path, language, "Title", path,
            [.. sections.Select(section => new ContentSection(section.Heading, Anchor: null, section.Text))]);

    private static ContentChunk Chunk(string text, Language language, ReadOnlyMemory<float> embedding, string model = "multilingual-e5-small") =>
        ContentChunk.Create(ContentOwnerType.Page, text, language, 0, "Title", null, "/about", text, model, new string('0', 64), embedding);

    /// <summary>A vector of the model's size that points somewhere in the plane of the first two axes.</summary>
    private static ReadOnlyMemory<float> Direction(float x, float y)
    {
        var vector = new float[384];
        vector[0] = x;
        vector[1] = y;
        return vector;
    }

    private sealed class FakeSource : IContentSource
    {
        public IReadOnlyList<ContentDocument> Documents { get; set; } = [];

        public ContentOwnerType OwnerType => ContentOwnerType.Page;

        public Task<IReadOnlyList<ContentDocument>> ReadAsync(string? ownerKey, CancellationToken ct) => Task.FromResult(Documents);
    }

    private sealed class CountingGenerator(string modelId) : IEmbeddingGenerator<string, Embedding<float>>
    {
        public List<string> Embedded { get; } = [];

        public bool Fails { get; set; }

        public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
            IEnumerable<string> values, EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default)
        {
            if (Fails)
            {
                throw new InvalidOperationException("The model is broken.");
            }

            var texts = values.ToList();
            Embedded.AddRange(texts);
            return Task.FromResult(new GeneratedEmbeddings<Embedding<float>>(texts.Select(_ => new Embedding<float>(Direction(1, 0)))));
        }

        public object? GetService(Type serviceType, object? serviceKey = null) =>
            serviceType == typeof(EmbeddingGeneratorMetadata) ? new EmbeddingGeneratorMetadata("test", null, modelId, 384) : null;

        public void Dispose()
        {
        }
    }

    private sealed class CapturingInterceptor : DbCommandInterceptor
    {
        public NpgsqlCommand? Command { get; private set; }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            Command = ((NpgsqlCommand)command).Clone();
            return ValueTask.FromResult(result);
        }
    }
}
