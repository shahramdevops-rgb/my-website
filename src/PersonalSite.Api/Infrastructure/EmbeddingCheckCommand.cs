using System.Diagnostics;
using System.Globalization;
using Microsoft.Extensions.AI;
using PersonalSite.Application.Common.Embeddings;

namespace PersonalSite.Api.Infrastructure;

/// <summary>
/// Run as <c>dotnet PersonalSite.Api.dll --embedding-check</c> (in production:
/// <c>docker compose run --rm --no-deps api --embedding-check</c>). Loads the embedding model, checks that it understands
/// Persian, prints how long it takes and how much memory it uses on this machine, and exits: 0 if the check passed, else 1.
/// Needs no database and starts no web server.
/// </summary>
public static class EmbeddingCheckCommand
{
    public const string Argument = "--embedding-check";

    // Input for the measurement, never shown to a visitor.
    private const string _question = "چطور رمز عبورم را عوض کنم؟";
    private const string _sameMeaning = "روش تغییر گذرواژه چیست؟";
    private const string _unrelated = "بهترین رستوران شهر کجاست؟";

    private const int _runs = 50;

    public static async Task<int> RunAsync(IEmbeddingGenerator<string, Embedding<float>> generator, CancellationToken ct)
    {
        var started = Stopwatch.GetTimestamp();
        var question = await generator.EmbedQuestionAsync(_question, ct);
        Print($"model loaded and first text embedded in {Milliseconds(started):0} ms");

        var same = Similarity(question, await generator.EmbedQuestionAsync(_sameMeaning, ct));
        var unrelated = Similarity(question, await generator.EmbedQuestionAsync(_unrelated, ct));
        Print($"similarity: same meaning {same:0.000}, unrelated {unrelated:0.000}");

        var questionTimes = await MeasureAsync(() => generator.EmbedQuestionAsync(_question, ct));
        Print($"one question: median {questionTimes[_runs / 2]:0.0} ms, slowest {questionTimes[^1]:0.0} ms");

        string[] passage = [string.Join(' ', Enumerable.Repeat(_question, 20))];
        var passageTimes = await MeasureAsync(() => generator.EmbedPassagesAsync(passage, ct));
        Print($"one passage of {passage[0].Length} characters: median {passageTimes[_runs / 2]:0.0} ms, slowest {passageTimes[^1]:0.0} ms");

        Print($"memory of this process: {Environment.WorkingSet / 1024 / 1024} MB");
        return same > unrelated ? 0 : 1;
    }

    private static async Task<double[]> MeasureAsync<T>(Func<Task<T>> embed)
    {
        var times = new double[_runs];
        for (var i = 0; i < _runs; i++)
        {
            var started = Stopwatch.GetTimestamp();
            await embed();
            times[i] = Milliseconds(started);
        }

        Array.Sort(times);
        return times;
    }

    private static double Milliseconds(long started) => Stopwatch.GetElapsedTime(started).TotalMilliseconds;

    // Both vectors have length 1, so the dot product is the cosine of the angle between them.
    private static float Similarity(ReadOnlyMemory<float> a, ReadOnlyMemory<float> b) =>
        a.ToArray().Zip(b.ToArray(), (x, y) => x * y).Sum();

    private static void Print(FormattableString line) => Console.WriteLine(line.ToString(CultureInfo.InvariantCulture));
}
