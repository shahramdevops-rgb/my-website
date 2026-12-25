using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace PersonalSite.Application.Search;

/// <summary>
/// Cuts a document into pieces for the embedding model. A piece never crosses a section, and a long section is cut
/// between lines, then between sentences: one vector for a long text means a bit of everything in it and is close to
/// nothing in particular.
/// </summary>
public static partial class ContentChunker
{
    /// <summary>
    /// Measured with the questions in <c>questions.json</c> on the real pages: pieces of 500 characters found the right
    /// passage more often than whole sections, in both languages. Also far below the 512 tokens the model reads.
    /// </summary>
    public const int MaxLength = 500;

    public static IReadOnlyList<ContentPassage> Split(ContentDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return
        [
            .. from section in document.Sections
               let path = section.Anchor is null ? document.Path : $"{document.Path}#{section.Anchor}"
               from text in SplitText(section.Text)
               select new ContentPassage(document.Title, section.Heading, path, text),
        ];
    }

    private static IEnumerable<string> SplitText(string text)
    {
        var piece = new StringBuilder();
        foreach (var (part, separator) in Parts(text))
        {
            if (piece.Length > 0 && piece.Length + separator.Length + part.Length > MaxLength)
            {
                yield return piece.ToString();
                piece.Clear();
            }

            piece.Append(piece.Length > 0 ? separator : string.Empty).Append(part);
        }

        if (piece.Length > 0)
        {
            yield return piece.ToString();
        }
    }

    /// <summary>The smallest parts to put together again, none longer than <see cref="MaxLength"/>, each with what joins it to the one before.</summary>
    private static IEnumerable<(string Part, string Separator)> Parts(string text)
    {
        foreach (var line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var separator = "\n";
            foreach (var sentence in line.Length <= MaxLength ? [line] : SentenceEnd().Split(line))
            {
                // A "sentence" without an end, such as a long list of names: cut between words, or anywhere if it has none.
                foreach (var part in sentence.Length <= MaxLength ? [sentence] : LongRun().Matches(sentence).Select(match => match.Value))
                {
                    yield return (part, separator);
                    separator = " ";
                }
            }
        }
    }

    [GeneratedRegex(@"(?<=[.!?؟…])\s+", RegexOptions.CultureInvariant)]
    private static partial Regex SentenceEnd();

    [GeneratedRegex(@"\S(?:.{0,498}\S)?(?=\s|$)|\S{1,500}", RegexOptions.CultureInvariant)]
    private static partial Regex LongRun();
}

/// <summary>A piece of a document: what one vector stands for.</summary>
public sealed record ContentPassage(string Title, string? Heading, string Path, string Text)
{
    /// <summary>
    /// What the model reads: a piece alone often doesn't say what it is about ("I built it on my own"), so its title and
    /// heading go first.
    /// </summary>
    public string EmbeddingInput => Heading is null ? $"{Title}\n{Text}" : $"{Title} › {Heading}\n{Text}";

    /// <summary>See <see cref="Domain.Search.ContentChunk.InputHash"/>.</summary>
    public string InputHash(string model) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{model}\n{EmbeddingInput}")));
}
