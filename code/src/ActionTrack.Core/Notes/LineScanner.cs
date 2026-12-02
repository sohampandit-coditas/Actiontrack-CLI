using System.Text.RegularExpressions;

namespace ActionTrack.Core.Notes;

/// <summary>Finds checkbox lines in a note, skipping quotes, code fences and HTML comments (REQ-ING-4).</summary>
public static partial class LineScanner
{
    private const string CommentOpen = "<!--";
    private const string CommentClose = "-->";

    public static ScanResult Scan(string noteText)
    {
        string[] lines = noteText.Split('\n').Select(line => line.TrimEnd('\r')).ToArray();
        List<CheckboxLine> checkboxes = new();
        List<UnparsedLine> unparsed = new();

        string? openFence = null;
        bool insideComment = false;

        for (int index = 0; index < lines.Length; index++)
        {
            string line = lines[index];
            int lineNumber = index + 1;

            if (insideComment)
            {
                insideComment = !line.Contains(CommentClose, StringComparison.Ordinal);
                continue;
            }

            string trimmed = line.TrimStart();
            if (openFence is not null)
            {
                openFence = trimmed.StartsWith(openFence, StringComparison.Ordinal) ? null : openFence;
                continue;
            }

            if (FenceStart().Match(trimmed) is { Success: true } fence)
            {
                openFence = fence.Value;
                continue;
            }

            string visible = RemoveComments(line, out bool commentStaysOpen);
            insideComment = commentStaysOpen;
            if (visible.TrimStart().StartsWith('>'))
            {
                continue;
            }

            Classify(visible, lineNumber, NextLineIsTableSeparator(lines, index), checkboxes, unparsed);
        }

        return new ScanResult(checkboxes, unparsed);
    }

    private static void Classify(string line, int lineNumber, bool nextIsSeparator, List<CheckboxLine> checkboxes, List<UnparsedLine> unparsed)
    {
        Match checkbox = DashCheckbox().Match(line);
        if (checkbox.Success)
        {
            bool completed = !checkbox.Groups["mark"].Value.Equals(" ", StringComparison.Ordinal);
            checkboxes.Add(new CheckboxLine(lineNumber, completed, checkbox.Groups["text"].Value.Trim()));
            return;
        }

        string text = line.Trim();
        if (OtherBulletCheckbox().IsMatch(line))
        {
            unparsed.Add(new UnparsedLine(lineNumber, UnparsedKind.AsteriskOrPlusBullet, text));
        }
        else if (ActionPrefix().IsMatch(line))
        {
            unparsed.Add(new UnparsedLine(lineNumber, UnparsedKind.ActionPrefix, text));
        }
        else if (IsTableDataRow(text, nextIsSeparator))
        {
            unparsed.Add(new UnparsedLine(lineNumber, UnparsedKind.TableRow, text));
        }
    }

    private static bool IsTableDataRow(string text, bool nextIsSeparator) =>
        text.StartsWith('|') && !TableSeparator().IsMatch(text) && !nextIsSeparator;

    private static bool NextLineIsTableSeparator(string[] lines, int index) =>
        index + 1 < lines.Length && TableSeparator().IsMatch(lines[index + 1].Trim());

    /// <summary>Strips complete comments; when one is left open, returns the text before it and flags it.</summary>
    private static string RemoveComments(string line, out bool commentStaysOpen)
    {
        string withoutClosed = ClosedComment().Replace(line, string.Empty);
        int open = withoutClosed.IndexOf(CommentOpen, StringComparison.Ordinal);
        commentStaysOpen = open >= 0;
        return commentStaysOpen ? withoutClosed[..open] : withoutClosed;
    }

    [GeneratedRegex(@"^(```|~~~)")]
    private static partial Regex FenceStart();

    [GeneratedRegex(@"^\s*-\s\[(?<mark> |x|X)\]\s+(?<text>\S.*)$")]
    private static partial Regex DashCheckbox();

    [GeneratedRegex(@"^\s*[*+]\s\[( |x|X)\]\s+\S")]
    private static partial Regex OtherBulletCheckbox();

    [GeneratedRegex(@"^\s*ACTION:\s*\S", RegexOptions.IgnoreCase)]
    private static partial Regex ActionPrefix();

    [GeneratedRegex(@"^\|[\s:\-|]+\|?$")]
    private static partial Regex TableSeparator();

    [GeneratedRegex(@"<!--.*?-->")]
    private static partial Regex ClosedComment();
}
