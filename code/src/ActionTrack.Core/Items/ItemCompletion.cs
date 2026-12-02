namespace ActionTrack.Core.Items;

public enum MarkDoneOutcome
{
    Marked,
    AlreadyDone,
    NotFound,
}

/// <summary>The result of `done`. <see cref="Items"/> is the full list to save; <see cref="Item"/> is the one that matched, or null.</summary>
public sealed record MarkDoneResult(MarkDoneOutcome Outcome, IReadOnlyList<ActionItem> Items, ActionItem? Item);

/// <summary>Marks items done by id (REQ-DON-1..3).</summary>
public static class ItemCompletion
{
    /// <summary>Matches the id ignoring case. Changes nothing when the id is unknown or the item is already done, however it got done.</summary>
    public static MarkDoneResult MarkDone(IReadOnlyList<ActionItem> items, string id, DateTimeOffset markedAt)
    {
        string wanted = id.Trim();
        ActionItem? match = items.FirstOrDefault(item => item.Id.Equals(wanted, StringComparison.OrdinalIgnoreCase));

        if (match is null)
        {
            return new MarkDoneResult(MarkDoneOutcome.NotFound, items, null);
        }

        if (match.IsDone)
        {
            return new MarkDoneResult(MarkDoneOutcome.AlreadyDone, items, match);
        }

        ActionItem marked = match with { CliDoneAt = markedAt };
        List<ActionItem> updated = items.Select(item => ReferenceEquals(item, match) ? marked : item).ToList();
        return new MarkDoneResult(MarkDoneOutcome.Marked, updated, marked);
    }
}
