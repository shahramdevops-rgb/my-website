using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace PersonalSite.Application.Assistant;

/// <summary>
/// Collects what the model writes and says which part of it a visitor may see. The beginning is held back until it can't be
/// <see cref="AssistantPrompt.NoAnswer"/> any more: it arrives in pieces ("NO", "_ANS", ...), and half a code word must
/// not appear on the page. That takes a few characters, so nobody notices the wait.
/// </summary>
internal sealed partial class ModelReply
{
    private readonly StringBuilder _text = new();
    private bool _isDecided;

    /// <summary>The model says that the passages don't hold the answer.</summary>
    public bool IsNoAnswer { get; private set; }

    public bool IsEmpty => string.IsNullOrWhiteSpace(_text.ToString());

    /// <summary>Takes the next piece; returns what to show now, often the piece itself, sometimes nothing.</summary>
    public string Add(string piece)
    {
        _text.Append(piece);
        if (_isDecided)
        {
            return IsNoAnswer ? string.Empty : piece;
        }

        var start = _text.ToString().TrimStart();
        return start.Length < AssistantPrompt.NoAnswer.Length && AssistantPrompt.NoAnswer.StartsWith(start, StringComparison.Ordinal)
            ? string.Empty
            : Decide(start);
    }

    /// <summary>Nothing follows; returns what was still held back.</summary>
    public string Complete() => _isDecided ? string.Empty : Decide(_text.ToString().TrimStart());

    /// <summary>
    /// The passages the text refers to, each once, in order of appearance: [2], [1, 3] and, in a Persian answer, [۲]. A
    /// number without a passage is a mistake of the model and left out.
    /// </summary>
    public IReadOnlyList<int> CitedPassages(int passageCount) =>
    [
        .. Citation().Matches(_text.ToString())
            .SelectMany(match => match.Groups["number"].Captures)
            .Select(number => ToNumber(number.Value))
            .Where(number => number >= 1 && number <= passageCount)
            .Distinct(),
    ];

    private string Decide(string start)
    {
        _isDecided = true;
        IsNoAnswer = start.StartsWith(AssistantPrompt.NoAnswer, StringComparison.Ordinal);
        return IsNoAnswer ? string.Empty : start;
    }

    // int.Parse knows only 0-9.
    private static int ToNumber(string digits) =>
        digits.Aggregate(0, (number, digit) => (number * 10) + CharUnicodeInfo.GetDecimalDigitValue(digit));

    // \d is every decimal digit of Unicode, the Persian ones too. Two at most: there are never a hundred passages.
    [GeneratedRegex(@"\[\s*(?<number>\d{1,2})(?:\s*[,،]\s*(?<number>\d{1,2}))*\s*\]")]
    private static partial Regex Citation();
}
