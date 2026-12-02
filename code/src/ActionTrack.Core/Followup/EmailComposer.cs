using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ActionTrack.Core.Items;
using ActionTrack.Core.People;

namespace ActionTrack.Core.Followup;

/// <summary>Writes the short follow-up email for one person (REQ-FUP-3). Pure: same input, same text.</summary>
public static partial class EmailComposer
{
    private const string DateFormat = "yyyy-MM-dd";
    private const string ClosingLine = "Reply with anything that is done or blocked.";

    /// <summary>
    /// One line per item, overdue first, then open. Both groups run oldest due date first, undated last.
    /// Done items passed in are left out, so the caller does not have to filter twice.
    /// </summary>
    public static DraftRequest Compose(Person person, string email, IEnumerable<ActionItem> items, DateOnly today)
    {
        List<ActionItem> overdue = ItemsWithStatus(items, ItemStatus.Overdue, today);
        List<ActionItem> open = ItemsWithStatus(items, ItemStatus.Open, today);

        StringBuilder body = new();
        AddLine(body, $"Hi {person.FirstName},");
        AddLine(body, string.Empty);
        AppendSection(body, "Overdue:", overdue, item => OverdueLine(item, today));
        AppendSection(body, "Open:", open, OpenLine);
        body.Append(ClosingLine);

        return new DraftRequest(email, Subject(overdue.Count, open.Count), body.ToString());
    }

    private static string Subject(int overdueCount, int openCount)
    {
        List<string> parts = new();
        if (overdueCount > 0)
        {
            parts.Add($"{overdueCount} overdue");
        }

        if (openCount > 0)
        {
            parts.Add($"{openCount} open");
        }

        return $"Action items: {string.Join(", ", parts)}";
    }

    private static List<ActionItem> ItemsWithStatus(IEnumerable<ActionItem> items, ItemStatus status, DateOnly today) =>
        items
            .Where(item => StatusCalculator.For(item, today) == status)
            .OrderBy(item => item.DueDate is null)
            .ThenBy(item => item.DueDate)
            .ThenBy(item => item.Id, StringComparer.Ordinal)
            .ToList();

    private static void AppendSection(StringBuilder body, string heading, List<ActionItem> items, Func<ActionItem, string> line)
    {
        if (items.Count == 0)
        {
            return;
        }

        AddLine(body, heading);
        foreach (ActionItem item in items)
        {
            AddLine(body, line(item));
        }

        AddLine(body, string.Empty);
    }

    /// <summary>Always "\n", so the email text is the same on every operating system.</summary>
    private static void AddLine(StringBuilder body, string text) => body.Append(text).Append('\n');

    private static string OverdueLine(ActionItem item, DateOnly today)
    {
        DateOnly due = item.DueDate!.Value;
        int daysOverdue = today.DayNumber - due.DayNumber;
        return $"- {Capitalised(item.Task)} (due {due.ToString(DateFormat, CultureInfo.InvariantCulture)}, {daysOverdue} days overdue, from {SourceLabel(item)})";
    }

    private static string OpenLine(ActionItem item)
    {
        string due = item.DueDate is { } date ? $"due {date.ToString(DateFormat, CultureInfo.InvariantCulture)}" : "no due date";
        return $"- {Capitalised(item.Task)} ({due})";
    }

    /// <summary>"billing migration sync 2026-09-03", from the first note that mentioned the item.</summary>
    private static string SourceLabel(ActionItem item)
    {
        Mention first = item.Mentions[0];
        string name = DatePrefix().Replace(Path.GetFileNameWithoutExtension(first.File), string.Empty).Replace('-', ' ');
        return $"{name} {first.MeetingDate.ToString(DateFormat, CultureInfo.InvariantCulture)}";
    }

    private static string Capitalised(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];

    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}-")]
    private static partial Regex DatePrefix();
}
