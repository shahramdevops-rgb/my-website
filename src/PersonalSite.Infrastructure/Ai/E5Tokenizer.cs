using Microsoft.ML.Tokenizers;

namespace PersonalSite.Infrastructure.Ai;

/// <summary>
/// Cuts a text into the word pieces the model knows and returns their numbers, exactly as the model's original
/// tokenizer does (<c>E5TokenizerTests</c> compares with it).
/// </summary>
internal sealed class E5Tokenizer
{
    /// <summary>The longest input the model was trained on, including the start and end marks.</summary>
    public const int MaxTokens = 512;

    private const long _startId = 0;
    private const long _endId = 2;
    private const long _unknownId = 3;

    private readonly SentencePieceTokenizer _pieces;

    private E5Tokenizer(SentencePieceTokenizer pieces) => _pieces = pieces;

    public static E5Tokenizer Load(string path)
    {
        using var file = File.OpenRead(path);
        return new E5Tokenizer(SentencePieceTokenizer.Create(file, addBeginningOfSentence: false, addEndOfSentence: false));
    }

    /// <summary>
    /// The ids of <paramref name="text"/> between the start and end marks. What goes beyond <see cref="MaxTokens"/> is
    /// left out, and <paramref name="truncated"/> says so.
    /// </summary>
    public long[] Encode(string text, out bool truncated)
    {
        // White space around a text would become a token of its own.
        var pieces = _pieces.EncodeToIds(text.Trim());
        truncated = pieces.Count > MaxTokens - 2;
        var count = Math.Min(pieces.Count, MaxTokens - 2);

        var ids = new long[count + 2];
        ids[0] = _startId;
        for (var i = 0; i < count; i++)
        {
            // The file numbers its pieces from <unk> = 0; the model was trained with one more special token before
            // them, so every piece moves up by one. The unknown piece has a number of its own.
            ids[i + 1] = pieces[i] == _pieces.UnknownId ? _unknownId : pieces[i] + 1;
        }

        ids[^1] = _endId;
        return ids;
    }
}
