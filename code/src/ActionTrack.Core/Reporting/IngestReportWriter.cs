using ActionTrack.Core.Ingest;

namespace ActionTrack.Core.Reporting;

/// <summary>Prints the ingest summary as short plain lines (REQ-ING-8).</summary>
public static class IngestReportWriter
{
    public static void Write(TextWriter output, IngestReport report)
    {
        output.WriteLine($"Ingest of {report.Folder}");
        output.WriteLine(
            $"Files: {report.FilesScanned} .md scanned, {report.FilesIngested} read, {report.Skipped.Count} skipped, {report.FilesIgnored} other files ignored");

        WriteSkipped(output, report.Skipped);

        output.WriteLine(
            $"Items: {report.LinesFound} lines -> {report.ItemsInRun} items " +
            $"({report.ItemsNew} new, {report.ItemsAlreadyKnown} already known, {report.DuplicateLinesMerged} duplicate lines merged)");
        output.WriteLine(
            $"  done {report.ItemsDone} | ambiguous owner {report.ItemsAmbiguousOwner} | unknown owner {report.ItemsUnknownOwner} | " +
            $"no owner {report.ItemsNoOwner} | no due date {report.ItemsNoDueDate}");

        if (report.ItemsKeptFromEarlierRuns > 0)
        {
            output.WriteLine($"  {report.ItemsKeptFromEarlierRuns} items from earlier runs kept (their notes were not seen this time)");
        }

        WriteFlagged(output, "Lines not parsed", report.NotParsed);
        WriteFlagged(output, "Owner not parsed", report.OwnerNotParsed);
        WriteFlagged(output, "Due phrase not understood", report.DuePhraseNotUnderstood);
    }

    private static void WriteSkipped(TextWriter output, IReadOnlyList<SkippedFile> skipped)
    {
        if (skipped.Count == 0)
        {
            return;
        }

        output.WriteLine("Skipped files:");
        foreach (SkippedFile file in skipped)
        {
            output.WriteLine($"  {file.File}: {file.Reason}");
        }
    }

    private static void WriteFlagged(TextWriter output, string heading, IReadOnlyList<FlaggedLine> lines)
    {
        if (lines.Count == 0)
        {
            return;
        }

        output.WriteLine($"{heading} ({lines.Count}):");
        foreach (FlaggedLine line in lines)
        {
            output.WriteLine($"  {line.File}:{line.LineNumber}  {line.Detail}: {line.Text}");
        }
    }
}
