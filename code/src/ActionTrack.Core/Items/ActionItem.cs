using System.Text.Json.Serialization;
using ActionTrack.Core.People;

namespace ActionTrack.Core.Items;

/// <summary>One appearance of an item in a note. <see cref="DueDate"/> is the date that line stated, if any.</summary>
public sealed record Mention(string File, DateOnly MeetingDate, bool Completed, DateOnly? DueDate);

/// <summary>A tracked action item: every mention of the same owner and task, merged (REQ-DUP, REQ-STO-1).</summary>
/// <param name="PersonName">Roster name when <see cref="OwnerKind"/> is Resolved, otherwise null.</param>
/// <param name="NoteDone">True when the most recent mention was ticked [x].</param>
/// <param name="CliDoneAt">When `actiontrack done` marked it. Sticky: later ingests never clear it.</param>
public sealed record ActionItem(
    string Id,
    string OwnerText,
    OwnerKind OwnerKind,
    string? PersonName,
    string Task,
    DateOnly? DueDate,
    string? DuePhrase,
    IReadOnlyList<Mention> Mentions,
    bool NoteDone,
    DateTimeOffset? CliDoneAt)
{
    [JsonIgnore]
    public bool IsDone => NoteDone || CliDoneAt is not null;
}
