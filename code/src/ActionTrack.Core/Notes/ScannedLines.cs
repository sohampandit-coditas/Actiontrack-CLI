namespace ActionTrack.Core.Notes;

/// <summary>A "- [ ]" or "- [x]" line. <see cref="Completed"/> is true for [x] and [X].</summary>
public sealed record CheckboxLine(int LineNumber, bool Completed, string Text);

/// <summary>Why a line looked like an action but was not parsed (REQ-ING-4, AC-ING-4d).</summary>
public enum UnparsedKind
{
    /// <summary>A "* [ ]" or "+ [ ]" checkbox; only "-" bullets count.</summary>
    AsteriskOrPlusBullet,

    /// <summary>A row of a markdown table.</summary>
    TableRow,

    /// <summary>A line starting "ACTION:".</summary>
    ActionPrefix,
}

public sealed record UnparsedLine(int LineNumber, UnparsedKind Kind, string Text);

/// <summary>Everything the scanner found in one note.</summary>
public sealed record ScanResult(IReadOnlyList<CheckboxLine> Checkboxes, IReadOnlyList<UnparsedLine> Unparsed);
