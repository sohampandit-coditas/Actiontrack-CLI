using ActionTrack.Core.People;

namespace ActionTrack.Core.Items;

/// <summary>How an item's owner is written on screen and in reports.</summary>
public static class OwnerLabel
{
    public const string Empty = "-";

    /// <summary>Roster name when resolved; "Priya (ambiguous)" or "Zed?" otherwise; "-" for no owner.</summary>
    public static string For(ActionItem item) => item.OwnerKind switch
    {
        OwnerKind.Resolved => item.PersonName!,
        OwnerKind.Ambiguous => $"{item.OwnerText} (ambiguous)",
        OwnerKind.Unknown => $"{item.OwnerText}?",
        OwnerKind.None => Empty,
        _ => throw new ArgumentOutOfRangeException(nameof(item), item.OwnerKind, "Unhandled owner kind"),
    };
}
