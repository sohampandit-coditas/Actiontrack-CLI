using System.Text.RegularExpressions;
using ActionTrack.Core.Dates;
using ActionTrack.Core.Notes;
using ActionTrack.Core.People;

namespace ActionTrack.Core.Items;

/// <summary>Splits a checkbox line "Owner to task by date" into its parts (REQ-ING-5, REQ-DATE).</summary>
public sealed partial class ItemLineParser(PersonResolver personResolver)
{
    private static readonly HashSet<string> NoOwnerWords =
        new(["everyone", "someone", "anyone", "team", "tbd"], StringComparer.OrdinalIgnoreCase);

    /// <summary>Splits at the first " to ". A line without one gets no owner and keeps its whole text as the task.</summary>
    public ParsedMention Parse(CheckboxLine line, DateOnly meetingDate)
    {
        Match split = OwnerAndTask().Match(line.Text);
        bool hasOwnerPart = split.Success;

        OwnerResolution owner = hasOwnerPart ? ResolveOwner(split.Groups["owner"].Value.Trim()) : OwnerResolution.NoOwner;
        string taskText = hasOwnerPart ? split.Groups["task"].Value.Trim() : line.Text;
        DueExtraction due = DuePhraseExtractor.Extract(taskText, meetingDate);

        return new ParsedMention(
            line.LineNumber,
            line.Completed,
            owner,
            due.TaskText,
            due.DuePhrase,
            due.DueDate,
            OwnerNotParsed: !hasOwnerPart,
            due.ByPhraseNotUnderstood);
    }

    private OwnerResolution ResolveOwner(string ownerText)
    {
        if (NoOwnerWords.Contains(ownerText))
        {
            return new OwnerResolution(OwnerKind.None, ownerText, null);
        }

        // Two people share the line (O2): nobody can be chosen, so keep the text as written.
        return IsCompound(ownerText)
            ? new OwnerResolution(OwnerKind.Unknown, ownerText, null)
            : personResolver.Resolve(ownerText);
    }

    private static bool IsCompound(string ownerText) => CompoundOwnerMarker().IsMatch(ownerText);

    [GeneratedRegex(@"^(?<owner>.+?)\s+to\s+(?<task>\S.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex OwnerAndTask();

    [GeneratedRegex(@"[&(,]|\sand\s", RegexOptions.IgnoreCase)]
    private static partial Regex CompoundOwnerMarker();
}
