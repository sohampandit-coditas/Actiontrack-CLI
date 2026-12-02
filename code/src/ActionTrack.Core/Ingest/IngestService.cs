using ActionTrack.Core.Items;
using ActionTrack.Core.Notes;
using ActionTrack.Core.People;

namespace ActionTrack.Core.Ingest;

/// <summary>What an ingest produced: the items to store, and the report to show.</summary>
public sealed record IngestOutcome(IReadOnlyList<ActionItem> ItemsToStore, IngestReport Report);

/// <summary>Reads every .md note in a folder, merges the items, and keeps what earlier runs stored (REQ-ING-1..8, REQ-STO-3).</summary>
public sealed class IngestService
{
    private const string NoteExtension = ".md";

    /// <summary>
    /// Never writes to the folder. Items already in <paramref name="existingItems"/> keep their done mark from `actiontrack done`;
    /// items whose notes are gone are kept unchanged.
    /// </summary>
    public IngestOutcome Ingest(string folder, Roster roster, IReadOnlyList<ActionItem> existingItems)
    {
        ItemLineParser lineParser = new(new PersonResolver(roster));
        List<string> allFiles = Directory.EnumerateFiles(folder).OrderBy(path => path, StringComparer.Ordinal).ToList();
        List<string> noteFiles = allFiles.Where(IsNote).ToList();

        List<SourcedMention> mentions = new();
        List<SkippedFile> skipped = new();
        List<FlaggedLine> notParsed = new();
        List<FlaggedLine> ownerNotParsed = new();
        List<FlaggedLine> byNotUnderstood = new();

        foreach (string path in noteFiles)
        {
            string fileName = Path.GetFileName(path);
            try
            {
                SkippedFile? problem = ReadNote(path, fileName, lineParser, mentions, notParsed, ownerNotParsed, byNotUnderstood);
                if (problem is not null)
                {
                    skipped.Add(problem);
                }
            }
            catch (Exception error)
            {
                // Deliberately broad: one bad file must never stop the run (REQ-ING-3, REQ-NFR-4). The error is reported, not hidden.
                skipped.Add(new SkippedFile(fileName, $"unexpected error ({error.GetType().Name}): {error.Message}"));
            }
        }

        IReadOnlyList<ActionItem> merged = ItemMerger.Merge(mentions);
        IReadOnlyList<ActionItem> stored = CombineWithExisting(merged, existingItems, out int alreadyKnown, out int keptFromEarlier);

        IngestReport report = new(
            folder,
            FilesScanned: noteFiles.Count,
            FilesIngested: noteFiles.Count - skipped.Count,
            FilesIgnored: allFiles.Count - noteFiles.Count,
            skipped,
            LinesFound: mentions.Count,
            ItemsInRun: merged.Count,
            ItemsNew: merged.Count - alreadyKnown,
            ItemsAlreadyKnown: alreadyKnown,
            ItemsDone: stored.Count(item => item.IsDone),
            ItemsAmbiguousOwner: merged.Count(item => item.OwnerKind == OwnerKind.Ambiguous),
            ItemsUnknownOwner: merged.Count(item => item.OwnerKind == OwnerKind.Unknown),
            ItemsNoOwner: merged.Count(item => item.OwnerKind == OwnerKind.None),
            ItemsNoDueDate: merged.Count(item => item.DueDate is null),
            ItemsKeptFromEarlierRuns: keptFromEarlier,
            notParsed,
            ownerNotParsed,
            byNotUnderstood);

        return new IngestOutcome(stored, report);
    }

    private static bool IsNote(string path) => Path.GetExtension(path).Equals(NoteExtension, StringComparison.OrdinalIgnoreCase);

    /// <summary>Adds one note's mentions to the lists. Returns why the note was skipped, or null when it was read.</summary>
    private static SkippedFile? ReadNote(
        string path,
        string fileName,
        ItemLineParser lineParser,
        List<SourcedMention> mentions,
        List<FlaggedLine> notParsed,
        List<FlaggedLine> ownerNotParsed,
        List<FlaggedLine> byNotUnderstood)
    {
        NoteReadResult read = NoteReader.Read(path);
        if (read.Text is null)
        {
            return new SkippedFile(fileName, read.SkipReason!);
        }

        NoteMetadataResult metadata = NoteMetadataParser.Parse(read.Text);
        if (metadata.Metadata is null)
        {
            return new SkippedFile(fileName, metadata.Problem!);
        }

        DateOnly meetingDate = metadata.Metadata.MeetingDate;
        ScanResult scan = LineScanner.Scan(read.Text);

        foreach (UnparsedLine line in scan.Unparsed)
        {
            notParsed.Add(new FlaggedLine(fileName, line.LineNumber, UnparsedKindText.Describe(line.Kind), line.Text));
        }

        foreach (CheckboxLine checkbox in scan.Checkboxes)
        {
            ParsedMention parsed = lineParser.Parse(checkbox, meetingDate);
            mentions.Add(new SourcedMention(fileName, meetingDate, parsed));

            if (parsed.OwnerNotParsed)
            {
                ownerNotParsed.Add(new FlaggedLine(fileName, checkbox.LineNumber, "no \" to \" found, so no owner", checkbox.Text));
            }

            if (parsed.ByPhraseNotUnderstood)
            {
                byNotUnderstood.Add(new FlaggedLine(fileName, checkbox.LineNumber, "\"by ...\" phrase not understood, no due date", checkbox.Text));
            }
        }

        return null;
    }

    /// <summary>Carries `done` marks onto matching new items and keeps items this run did not see.</summary>
    private static IReadOnlyList<ActionItem> CombineWithExisting(
        IReadOnlyList<ActionItem> merged,
        IReadOnlyList<ActionItem> existingItems,
        out int alreadyKnown,
        out int keptFromEarlier)
    {
        Dictionary<string, ActionItem> existingById = existingItems.ToDictionary(item => item.Id, StringComparer.Ordinal);

        List<ActionItem> combined = merged
            .Select(item => existingById.TryGetValue(item.Id, out ActionItem? earlier) ? item with { CliDoneAt = earlier.CliDoneAt } : item)
            .ToList();

        alreadyKnown = merged.Count(item => existingById.ContainsKey(item.Id));

        HashSet<string> seenIds = merged.Select(item => item.Id).ToHashSet(StringComparer.Ordinal);
        List<ActionItem> unseen = existingItems.Where(item => !seenIds.Contains(item.Id)).ToList();
        keptFromEarlier = unseen.Count;

        combined.AddRange(unseen);
        return combined.OrderBy(item => item.Id, StringComparer.Ordinal).ToList();
    }
}
