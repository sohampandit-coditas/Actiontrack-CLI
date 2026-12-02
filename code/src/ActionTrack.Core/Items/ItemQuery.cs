namespace ActionTrack.Core.Items;

/// <summary>The list filters. A null field means "do not filter on this" (REQ-LST-3).</summary>
public sealed record ItemFilter(string? Owner, ItemStatus? Status, DateOnly? DueBefore);

/// <summary>Filters and orders items for `list`.</summary>
public static class ItemQuery
{
    /// <summary>Items matching every filter, sorted by due date (no date last) then id.</summary>
    public static IReadOnlyList<ActionItem> Apply(IEnumerable<ActionItem> items, ItemFilter filter, DateOnly today) =>
        items
            .Where(item => filter.Owner is null || MatchesOwner(item, filter.Owner))
            .Where(item => filter.Status is null || StatusCalculator.For(item, today) == filter.Status)
            .Where(item => filter.DueBefore is null || (item.DueDate is { } due && due < filter.DueBefore))
            .OrderBy(item => item.DueDate is null)
            .ThenBy(item => item.DueDate)
            .ThenBy(item => item.Id, StringComparer.Ordinal)
            .ToList();

    /// <summary>
    /// Matches the roster full name, its first name, or the owner as written in the notes.
    /// So "Priya" finds both Priyas and the ambiguous "Priya" items.
    /// </summary>
    private static bool MatchesOwner(ActionItem item, string ownerText)
    {
        string wanted = ownerText.Trim();
        string? firstName = item.PersonName?.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];

        return SameText(item.PersonName, wanted) || SameText(firstName, wanted) || SameText(item.OwnerText, wanted);
    }

    private static bool SameText(string? left, string right) => left is not null && left.Equals(right, StringComparison.OrdinalIgnoreCase);
}
