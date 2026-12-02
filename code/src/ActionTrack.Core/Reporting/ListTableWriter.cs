using ActionTrack.Core.Items;

namespace ActionTrack.Core.Reporting;

/// <summary>Prints items as an aligned plain-text table (REQ-LST-1).</summary>
public static class ListTableWriter
{
    private const string DateFormat = "yyyy-MM-dd";
    private const string ColumnGap = "  ";
    private static readonly string[] Headers = ["ID", "STATUS", "OWNER", "DUE", "TASK", "SOURCE"];

    public static void Write(TextWriter output, IReadOnlyList<ActionItem> items, DateOnly today)
    {
        List<string[]> rows = items.Select(item => RowFor(item, today)).ToList();
        int[] widths = Headers.Select((header, column) => Math.Max(header.Length, rows.Select(row => row[column].Length).DefaultIfEmpty(0).Max())).ToArray();

        output.WriteLine(Format(Headers, widths));
        foreach (string[] row in rows)
        {
            output.WriteLine(Format(row, widths));
        }

        output.WriteLine($"{items.Count} items (as of {today.ToString(DateFormat)})");
    }

    private static string[] RowFor(ActionItem item, DateOnly today) =>
    [
        item.Id,
        StatusCalculator.For(item, today).ToString().ToLowerInvariant(),
        OwnerLabel.For(item),
        item.DueDate?.ToString(DateFormat) ?? OwnerLabel.Empty,
        item.Task,
        SourceText(item),
    ];

    private static string SourceText(ActionItem item)
    {
        string first = item.Mentions[0].File;
        return item.Mentions.Count == 1 ? first : $"{first} +{item.Mentions.Count - 1}";
    }

    private static string Format(string[] cells, int[] widths) =>
        string.Join(ColumnGap, cells.Select((cell, column) => cell.PadRight(widths[column]))).TrimEnd();
}
