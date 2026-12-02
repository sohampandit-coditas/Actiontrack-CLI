using System.Text.RegularExpressions;
using ActionTrack.Core.People;

namespace ActionTrack.Core.Items;

/// <summary>Builds the text that decides whether two lines are the same item (REQ-DUP-1).</summary>
public static partial class ItemKey
{
    private static readonly HashSet<string> IgnoredWords = new(["the", "a", "an"], StringComparer.Ordinal);

    /// <summary>Owner identity plus normalised task. A resolved Priya and an ambiguous "Priya" give different keys on purpose.</summary>
    public static string From(OwnerResolution owner, string task) => $"{OwnerKey(owner)}|{NormaliseTask(task)}";

    /// <summary>Lowercase, letters and digits only, without "the", "a", "an", single spaced.</summary>
    public static string NormaliseTask(string task)
    {
        string lettersAndDigits = NotLetterOrDigit().Replace(task.ToLowerInvariant(), " ");
        IEnumerable<string> words = lettersAndDigits
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(word => !IgnoredWords.Contains(word));
        return string.Join(' ', words);
    }

    private static string OwnerKey(OwnerResolution owner) => owner.Kind switch
    {
        OwnerKind.Resolved => owner.Person!.Name.ToLowerInvariant(),
        OwnerKind.Ambiguous => $"?ambiguous:{owner.OwnerText.ToLowerInvariant()}",
        OwnerKind.Unknown => $"?unknown:{owner.OwnerText.ToLowerInvariant()}",
        OwnerKind.None => "?none",
        _ => throw new ArgumentOutOfRangeException(nameof(owner), owner.Kind, "Unhandled owner kind"),
    };

    [GeneratedRegex(@"[^\p{L}\p{Nd}]+")]
    private static partial Regex NotLetterOrDigit();
}
