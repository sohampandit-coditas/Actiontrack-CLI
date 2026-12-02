using ActionTrack.Core.Followup;
using ActionTrack.Core.Items;

namespace ActionTrack.Core.Reporting;

/// <summary>Prints one line per person, then what was left out and why (REQ-FUP-2, REQ-FUP-7).</summary>
public static class FollowupReportWriter
{
    public static void Write(TextWriter output, FollowupReport report, string draftVerb)
    {
        output.WriteLine($"Follow-ups: {report.Drafts.Count(draft => draft.Error is null)} {draftVerb}, {report.Drafts.Count(draft => draft.Error is not null)} failed");
        foreach (OwnerDraft draft in report.Drafts)
        {
            string result = draft.Error is null ? $"draft {draft.DraftId}" : $"FAILED: {draft.Error}";
            output.WriteLine($"  {draft.PersonName} <{draft.Email}>: {Items(draft.ItemCount)}, {result}");
        }

        foreach (SkippedPerson person in report.SkippedPeople)
        {
            output.WriteLine($"  {person.PersonName}: no email, {person.Reason}");
        }

        WriteLeftOut(output, report);
    }

    private static void WriteLeftOut(TextWriter output, FollowupReport report)
    {
        if (report.AmbiguousOwnerItems.Count + report.UnknownOwnerItems.Count + report.NoOwnerItems.Count == 0)
        {
            return;
        }

        output.WriteLine("Not emailed:");
        if (report.AmbiguousOwnerItems.Count > 0)
        {
            string names = string.Join(", ", report.AmbiguousOwnerItems.Select(item => item.OwnerText).Distinct(StringComparer.OrdinalIgnoreCase));
            output.WriteLine($"  {Items(report.AmbiguousOwnerItems.Count)} need owner resolution (ambiguous: {names})");
        }

        if (report.UnknownOwnerItems.Count > 0)
        {
            output.WriteLine($"  {Items(report.UnknownOwnerItems.Count)} have an owner who is not in the roster or names two people");
        }

        if (report.NoOwnerItems.Count > 0)
        {
            output.WriteLine($"  {Items(report.NoOwnerItems.Count)} have no owner");
        }
    }

    private static string Items(int count) => count == 1 ? "1 item" : $"{count} items";
}
