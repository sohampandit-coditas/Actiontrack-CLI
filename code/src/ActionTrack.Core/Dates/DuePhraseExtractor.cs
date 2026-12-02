using System.Text.RegularExpressions;

namespace ActionTrack.Core.Dates;

/// <summary>What was left of a task once its due phrase was taken out, and the date that phrase meant.</summary>
/// <param name="TaskText">Task text without the due phrase, or the full text when none was found.</param>
/// <param name="DuePhrase">The original words, e.g. "Friday", or null.</param>
/// <param name="DueDate">The resolved date, or null.</param>
/// <param name="ByPhraseNotUnderstood">True when the text ends in "by ..." that could not be resolved.</param>
public sealed record DueExtraction(string TaskText, string? DuePhrase, DateOnly? DueDate, bool ByPhraseNotUnderstood);

/// <summary>Finds a trailing "by/on/for/due/from &lt;date&gt;" phrase in task text (REQ-DATE).</summary>
public static partial class DuePhraseExtractor
{
    private const string ByKeyword = "by";

    /// <summary>Takes the rightmost keyword whose remainder resolves. A "by" phrase nobody can resolve is flagged; other unresolved keywords stay plain task text.</summary>
    public static DueExtraction Extract(string taskText, DateOnly meetingDate)
    {
        string text = taskText.Trim();
        MatchCollection keywords = DueKeyword().Matches(text);

        for (int index = keywords.Count - 1; index >= 0; index--)
        {
            Match keyword = keywords[index];
            string phrase = text[(keyword.Index + keyword.Length)..].Trim();
            DateOnly? date = DueDateResolver.Resolve(phrase, meetingDate);
            if (date is not null)
            {
                string remainingTask = TrailingSeparators().Replace(text[..keyword.Index], string.Empty);
                return new DueExtraction(remainingTask, phrase.TrimEnd('.', ',', ';'), date, ByPhraseNotUnderstood: false);
            }
        }

        bool endsInUnresolvedBy = keywords.Count > 0
            && keywords[^1].Groups["keyword"].Value.Equals(ByKeyword, StringComparison.OrdinalIgnoreCase);
        return new DueExtraction(text, DuePhrase: null, DueDate: null, endsInUnresolvedBy);
    }

    [GeneratedRegex(@"(?<=\s)(?<keyword>by|on|for|due|from)\s+", RegexOptions.IgnoreCase)]
    private static partial Regex DueKeyword();

    [GeneratedRegex(@"[\s—–,:\-]+$")]
    private static partial Regex TrailingSeparators();
}
