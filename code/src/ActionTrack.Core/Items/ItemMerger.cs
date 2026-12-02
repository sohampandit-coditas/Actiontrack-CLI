namespace ActionTrack.Core.Items;

/// <summary>A parsed line together with the note it came from.</summary>
public sealed record SourcedMention(string File, DateOnly MeetingDate, ParsedMention Parsed);

/// <summary>Folds mentions of the same item into one <see cref="ActionItem"/> (REQ-DUP-1, REQ-DUP-2, REQ-ING-6).</summary>
public static class ItemMerger
{
    /// <summary>
    /// Items sorted by id. Status follows the most recent mention. Due date is the latest stated one,
    /// so a later mention without a date never clears an earlier date.
    /// </summary>
    public static IReadOnlyList<ActionItem> Merge(IEnumerable<SourcedMention> mentions)
    {
        List<IGrouping<string, SourcedMention>> groups = mentions
            .GroupBy(mention => ItemKey.From(mention.Parsed.Owner, mention.Parsed.Task), StringComparer.Ordinal)
            .ToList();

        Dictionary<string, string> idsByKey = ItemId.AssignUnique(groups.Select(group => group.Key).ToList());

        return groups
            .Select(group => BuildItem(idsByKey[group.Key], OldestFirst(group)))
            .OrderBy(item => item.Id, StringComparer.Ordinal)
            .ToList();
    }

    private static List<SourcedMention> OldestFirst(IEnumerable<SourcedMention> mentions) =>
        mentions
            .OrderBy(mention => mention.MeetingDate)
            .ThenBy(mention => mention.File, StringComparer.Ordinal)
            .ThenBy(mention => mention.Parsed.LineNumber)
            .ToList();

    private static ActionItem BuildItem(string id, List<SourcedMention> oldestFirst)
    {
        SourcedMention latest = oldestFirst[^1];
        SourcedMention? latestWithDueDate = oldestFirst.LastOrDefault(mention => mention.Parsed.DueDate is not null);

        return new ActionItem(
            id,
            latest.Parsed.Owner.OwnerText,
            latest.Parsed.Owner.Kind,
            latest.Parsed.Owner.Person?.Name,
            latest.Parsed.Task,
            latestWithDueDate?.Parsed.DueDate,
            latestWithDueDate?.Parsed.DuePhrase,
            oldestFirst.Select(ToMention).ToList(),
            NoteDone: latest.Parsed.Completed,
            CliDoneAt: null);
    }

    private static Mention ToMention(SourcedMention mention) =>
        new(mention.File, mention.MeetingDate, mention.Parsed.Completed, mention.Parsed.DueDate);
}
