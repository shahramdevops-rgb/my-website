using System.Diagnostics;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.ML.OnnxRuntime;
using PersonalSite.Application.Common.Embeddings;

namespace PersonalSite.Infrastructure.Ai;

/// <summary>
/// Embeddings from <c>multilingual-e5-small</c>, computed in this process with ONNX Runtime (ADR-014): no text leaves
/// the server. The model costs about 200 MB of memory, so it is loaded by the first call and not at startup: as long as
/// every <c>Ai.*</c> feature is off, nothing is spent. One instance serves the whole app.
/// </summary>
internal sealed partial class OnnxEmbeddingGenerator(IOptions<EmbeddingOptions> options, ILogger<OnnxEmbeddingGenerator> logger)
    : IEmbeddingGenerator<string, Embedding<float>>
{
    public const string ModelFile = "model.onnx";
    public const string TokenizerFile = "sentencepiece.bpe.model";
    public const string ModelId = "multilingual-e5-small";
    public const int Dimensions = 384;

    // Read by ONNX Runtime's native code when it starts; see DisableTelemetry.
    private const string _telemetryVariable = "ORT_DISABLE_TELEMETRY";

    private static readonly string[] _inputNames = ["input_ids", "attention_mask", "token_type_ids"];
    private static readonly string[] _outputNames = ["last_hidden_state"];

    private readonly EmbeddingGeneratorMetadata _metadata = new("onnxruntime", providerUri: null, ModelId, Dimensions);

    // One text at a time: the container has one CPU, so computing two at once only makes both slower and holds twice
    // the working memory. Taken per text, so a visitor's question waits for one passage of a re-index, not for all.
    private readonly SemaphoreSlim _gate = new(1, 1);
    private Model? _model;

    public async Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
        IEnumerable<string> values, EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(values);
        var prefix = PrefixFor(options);

        var embeddings = new GeneratedEmbeddings<Embedding<float>>();
        long tokens = 0;
        foreach (var value in values)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value, nameof(values));

            await _gate.WaitAsync(cancellationToken);
            try
            {
                _model ??= LoadModel();
                var ids = _model.Tokenizer.Encode(prefix + value, out var truncated);
                if (truncated)
                {
                    LogTruncated(E5Tokenizer.MaxTokens);
                }

                embeddings.Add(new Embedding<float>(Embed(_model.Session, ids)) { ModelId = ModelId });
                tokens += ids.Length;
            }
            finally
            {
                _gate.Release();
            }
        }

        embeddings.Usage = new UsageDetails { InputTokenCount = tokens, TotalTokenCount = tokens };
        return embeddings;
    }

    public object? GetService(Type serviceType, object? serviceKey = null)
    {
        ArgumentNullException.ThrowIfNull(serviceType);

        return serviceKey is not null ? null
            : serviceType == typeof(EmbeddingGeneratorMetadata) ? _metadata
            : serviceType.IsInstanceOfType(this) ? this
            : null;
    }

    public void Dispose()
    {
        _model?.Session.Dispose();
        _gate.Dispose();
    }

    /// <summary>The words the model was trained to see in front of a question and of a passage.</summary>
    private static string PrefixFor(EmbeddingGenerationOptions? options)
    {
        object? purpose = null;
        options?.AdditionalProperties?.TryGetValue(EmbeddingPurposeExtensions.PurposeProperty, out purpose);

        return purpose switch
        {
            EmbeddingPurpose.Question => "query: ",
            EmbeddingPurpose.Passage => "passage: ",
            _ => throw new ArgumentException(
                $"Say what the text is for: use {nameof(EmbeddingPurposeExtensions.EmbedQuestionAsync)} or {nameof(EmbeddingPurposeExtensions.EmbedPassagesAsync)}.",
                nameof(options)),
        };
    }

    private static float[] Embed(InferenceSession session, long[] ids)
    {
        long[] shape = [1, ids.Length];
        var mask = new long[ids.Length];
        Array.Fill(mask, 1);

        using var inputIds = OrtValue.CreateTensorValueFromMemory(ids, shape);
        using var attentionMask = OrtValue.CreateTensorValueFromMemory(mask, shape);
        using var tokenTypes = OrtValue.CreateTensorValueFromMemory(new long[ids.Length], shape);
        using var run = new RunOptions();
        using var outputs = session.Run(run, _inputNames, [inputIds, attentionMask, tokenTypes], _outputNames);

        return MeanOfLengthOne(outputs[0].GetTensorDataAsSpan<float>());
    }

    /// <summary>
    /// The model returns one vector per token, one after the other. Their mean is the vector of the text (that is how
    /// this model was trained), scaled to length 1.
    /// </summary>
    private static float[] MeanOfLengthOne(ReadOnlySpan<float> tokenVectors)
    {
        var sum = new float[Dimensions];
        for (var i = 0; i < tokenVectors.Length; i++)
        {
            sum[i % Dimensions] += tokenVectors[i];
        }

        var squares = 0f;
        foreach (var value in sum)
        {
            squares += value * value;
        }

        var length = MathF.Sqrt(squares);
        for (var i = 0; i < Dimensions; i++)
        {
            sum[i] /= length;
        }

        return sum;
    }

    private Model LoadModel()
    {
        var directory = Path.GetFullPath(options.Value.ModelPath);
        var modelPath = Path.Combine(directory, ModelFile);
        var tokenizerPath = Path.Combine(directory, TokenizerFile);
        if (!File.Exists(modelPath) || !File.Exists(tokenizerPath))
        {
            throw new FileNotFoundException(
                $"The embedding model is not in {directory}. Fetch it with: dotnet msbuild models/embedding-model.proj", modelPath);
        }

        var started = Stopwatch.GetTimestamp();
        DisableTelemetry();

        using var sessionOptions = new SessionOptions
        {
            // Without a number ONNX Runtime starts one thread per core of the host, not of the container's CPU limit.
            IntraOpNumThreads = 1,
            InterOpNumThreads = 1,

            // Memory over speed: without these three settings a question is about 20 % faster and the process keeps
            // about 50 MB more (a buffer that never shrinks, and a second copy of the weights in another layout).
            EnableCpuMemArena = false,
            EnableMemoryPattern = false,
        };
        sessionOptions.AddSessionConfigEntry("session.disable_prepacking", "1");

        var model = new Model(new InferenceSession(modelPath, sessionOptions), E5Tokenizer.Load(tokenizerPath));

        // Reading the tokenizer's 250,000 pieces leaves a lot of garbage. This happens once in the life of the process, so
        // it is worth handing the memory back now instead of whenever the next full collection comes.
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);

        LogLoaded(ModelId, Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        return model;
    }

    /// <summary>
    /// ONNX Runtime's official builds send usage data to Microsoft unless told not to. The environment variable stops
    /// all of it and has to exist before the process starts (the Dockerfile, launchSettings.json and CI set it): on Linux
    /// a variable set from .NET is invisible to native code. The call below stops everything but a first "started" event.
    /// </summary>
    private void DisableTelemetry()
    {
        OrtEnv.Instance().DisableTelemetryEvents();
        if (Environment.GetEnvironmentVariable(_telemetryVariable) != "1")
        {
            LogTelemetryVariableMissing(_telemetryVariable);
        }
    }

    [LoggerMessage(LogLevel.Information, "Embedding model {Model} loaded in {Elapsed:0} ms")]
    private partial void LogLoaded(string model, double elapsed);

    // The text itself is never logged: it may be a visitor's question.
    [LoggerMessage(LogLevel.Warning, "A text was longer than {MaxTokens} tokens; its embedding covers only the beginning")]
    private partial void LogTruncated(int maxTokens);

    [LoggerMessage(LogLevel.Warning, "{Variable}=1 is not set: ONNX Runtime may have sent a usage event to Microsoft")]
    private partial void LogTelemetryVariableMissing(string variable);

    private sealed record Model(InferenceSession Session, E5Tokenizer Tokenizer);
}
