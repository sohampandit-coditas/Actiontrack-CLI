namespace ActionTrack.Core.Items;

/// <summary>The status shown to the user. Never stored: it depends on today's date (REQ-LST-2).</summary>
public enum ItemStatus
{
    Open,
    Done,
    Overdue,
}

/// <summary>Works out an item's status for a given day.</summary>
public static class StatusCalculator
{
    /// <summary>Done wins. Otherwise overdue when the due date is before today; an item due today is still open.</summary>
    public static ItemStatus For(ActionItem item, DateOnly today)
    {
        if (item.IsDone)
        {
            return ItemStatus.Done;
        }

        return item.DueDate is { } due && due < today ? ItemStatus.Overdue : ItemStatus.Open;
    }
}
