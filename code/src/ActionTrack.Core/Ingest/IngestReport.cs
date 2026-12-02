using ActionTrack.Core.Notes;

namespace ActionTrack.Core.Ingest;

/// <summary>A note that was not ingested, and why (REQ-ING-3).</summary>
public sealed record SkippedFile(string File, string Reason);

/// <summary>A line the ingest noticed but did not turn into a normal item. <see cref="Detail"/> says why.</summary>
public sealed record FlaggedLine(string File, int LineNumber, string Detail, string Text);

/// <summary>Everything an ingest run wants the user to know (REQ-ING-8).</summary>
public sealed record IngestReport(
    string Folder,
    int FilesScanned,
    int FilesIngested,
    int FilesIgnored,
    IReadOnlyList<SkippedFile> Skipped,
    int LinesFound,
    int ItemsInRun,
    int ItemsNew,
    int ItemsAlreadyKnown,
    int ItemsDone,
    int ItemsAmbiguousOwner,
    int ItemsUnknownOwner,
    int ItemsNoOwner,
    int ItemsNoDueDate,
    int ItemsKeptFromEarlierRuns,
    IReadOnlyList<FlaggedLine> NotParsed,
    IReadOnlyList<FlaggedLine> OwnerNotParsed,
    IReadOnlyList<FlaggedLine> DuePhraseNotUnderstood)
{
    /// <summary>Lines that were found more than once and folded into an existing item.</summary>
    public int DuplicateLinesMerged => LinesFound - ItemsInRun;
}

/// <summary>Human wording for the reasons an unparsed line was left out.</summary>
public static class UnparsedKindText
{
    public static string Describe(UnparsedKind kind) => kind switch
    {
        UnparsedKind.AsteriskOrPlusBullet => "checkbox with * or + bullet (only - counts)",
        UnparsedKind.TableRow => "table row",
        UnparsedKind.ActionPrefix => "ACTION: line",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unhandled unparsed line kind"),
    };
}
