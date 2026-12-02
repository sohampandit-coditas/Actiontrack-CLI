using ActionTrack.Core.Items;
using ActionTrack.Core.People;

namespace ActionTrack.Tests.Items;

/// <summary>Builds small ActionItem values for tests that do not need the sample notes.</summary>
internal static class TestItems
{
    public static ActionItem Make(
        string id,
        string? person = "Karan Joshi",
        string task = "do the thing",
        string? due = null,
        bool noteDone = false,
        DateTimeOffset? cliDoneAt = null,
        OwnerKind? kind = null,
        string? ownerText = null,
        string file = "note.md",
        string meetingDate = "2026-09-01")
    {
        OwnerKind ownerKind = kind ?? (person is null ? OwnerKind.None : OwnerKind.Resolved);
        return new ActionItem(
            id,
            ownerText ?? person ?? string.Empty,
            ownerKind,
            ownerKind == OwnerKind.Resolved ? person : null,
            task,
            due is null ? null : DateOnly.Parse(due),
            DuePhrase: null,
            [new Mention(file, DateOnly.Parse(meetingDate), noteDone, due is null ? null : DateOnly.Parse(due))],
            noteDone,
            cliDoneAt);
    }
}
