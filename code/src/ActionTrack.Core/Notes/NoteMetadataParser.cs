using System.Globalization;
using System.Text.RegularExpressions;

namespace ActionTrack.Core.Notes;

/// <summary>Header facts of a note. Attendees is empty when the note lists none.</summary>
public sealed record NoteMetadata(DateOnly MeetingDate, IReadOnlyList<string> Attendees);

/// <summary>Either the metadata of a note, or the problem that makes the note malformed. Exactly one is set.</summary>
public sealed record NoteMetadataResult(NoteMetadata? Metadata, string? Problem);

/// <summary>Finds the meeting date and attendees from a "Date:" line or YAML front matter (REQ-ING-2).</summary>
public static partial class NoteMetadataParser
{
    private const string FrontMatterFence = "---";

    private static readonly HashSet<string> HeaderKeys = new(["date", "attendees"], StringComparer.OrdinalIgnoreCase);

    private static readonly string[] DateFormats =
    [
        "yyyy-MM-dd",
        "d MMMM yyyy",
        "d MMM yyyy",
        "dddd, d MMMM yyyy",
        "dddd d MMMM yyyy",
    ];

    public static NoteMetadataResult Parse(string noteText)
    {
        List<string> lines = noteText.Split('\n').Select(line => line.TrimEnd('\r')).ToList();
        Dictionary<string, string> fields = ReadFrontMatter(lines);
        if (!fields.ContainsKey("date"))
        {
            fields = ReadHeaderLines(lines);
        }

        if (!fields.TryGetValue("date", out string? dateText))
        {
            return Problem("no meeting date found (expected a \"Date:\" line or front matter \"date:\")");
        }

        if (!TryParseDate(dateText, out DateOnly meetingDate))
        {
            return Problem($"date \"{dateText}\" is not a recognised date");
        }

        IReadOnlyList<string> attendees = fields.TryGetValue("attendees", out string? list) ? SplitList(list) : [];
        return new NoteMetadataResult(new NoteMetadata(meetingDate, attendees), null);
    }

    private static NoteMetadataResult Problem(string message) => new(null, message);

    private static Dictionary<string, string> ReadFrontMatter(List<string> lines)
    {
        Dictionary<string, string> fields = new(StringComparer.OrdinalIgnoreCase);
        if (lines.Count == 0 || lines[0].Trim() != FrontMatterFence)
        {
            return fields;
        }

        foreach (string line in lines.Skip(1).TakeWhile(line => line.Trim() != FrontMatterFence))
        {
            Match field = KeyValue().Match(line);
            if (field.Success)
            {
                fields.TryAdd(field.Groups["key"].Value, Unquote(field.Groups["value"].Value));
            }
        }

        return fields;
    }

    private static Dictionary<string, string> ReadHeaderLines(List<string> lines)
    {
        Dictionary<string, string> fields = new(StringComparer.OrdinalIgnoreCase);
        foreach (string line in lines)
        {
            Match field = KeyValue().Match(line);
            if (field.Success && HeaderKeys.Contains(field.Groups["key"].Value))
            {
                fields.TryAdd(field.Groups["key"].Value, Unquote(field.Groups["value"].Value));
            }
        }

        return fields;
    }

    private static bool TryParseDate(string text, out DateOnly date) =>
        DateOnly.TryParseExact(text.Trim(), DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    private static List<string> SplitList(string text) =>
        text.Trim().Trim('[', ']')
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(Unquote)
            .ToList();

    private static string Unquote(string value) => value.Trim().Trim('"', '\'');

    [GeneratedRegex(@"^(?<key>[A-Za-z]+):\s*(?<value>.+?)\s*$")]
    private static partial Regex KeyValue();
}
