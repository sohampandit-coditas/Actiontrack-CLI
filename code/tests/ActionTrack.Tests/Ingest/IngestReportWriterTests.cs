using ActionTrack.Core.Ingest;
using ActionTrack.Core.Reporting;

namespace ActionTrack.Tests.Ingest;

/// <summary>Covers REQ-ING-8: the summary lists counts, skipped files and flagged lines.</summary>
public sealed class IngestReportWriterTests
{
    private static IngestReport ReportWith(
        IReadOnlyList<SkippedFile>? skipped = null,
        IReadOnlyList<FlaggedLine>? notParsed = null,
        int keptFromEarlier = 0) =>
        new("notes", FilesScanned: 3, FilesIngested: 2, FilesIgnored: 1, skipped ?? [], LinesFound: 10, ItemsInRun: 8,
            ItemsNew: 6, ItemsAlreadyKnown: 2, ItemsDone: 1, ItemsAmbiguousOwner: 3, ItemsUnknownOwner: 1, ItemsNoOwner: 2,
            ItemsNoDueDate: 4, keptFromEarlier, notParsed ?? [], [], []);

    private static string Render(IngestReport report)
    {
        StringWriter writer = new();
        IngestReportWriter.Write(writer, report);
        return writer.ToString();
    }

    [Fact]
    public void Counts_are_printed_on_plain_lines()
    {
        string text = Render(ReportWith());

        Assert.Contains("Files: 3 .md scanned, 2 read, 0 skipped, 1 other files ignored", text);
        Assert.Contains("Items: 10 lines -> 8 items (6 new, 2 already known, 2 duplicate lines merged)", text);
        Assert.Contains("done 1 | ambiguous owner 3 | unknown owner 1 | no owner 2 | no due date 4", text);
    }

    [Fact]
    public void Skipped_files_and_flagged_lines_are_listed_with_file_line_and_reason()
    {
        string text = Render(ReportWith(
            skipped: [new SkippedFile("scratch.md", "file is binary")],
            notParsed: [new FlaggedLine("offsite.md", 22, "table row", "| Anita | Brand kit |")]));

        Assert.Contains("scratch.md: file is binary", text);
        Assert.Contains("Lines not parsed (1):", text);
        Assert.Contains("offsite.md:22  table row: | Anita | Brand kit |", text);
    }

    [Fact]
    public void Sections_with_nothing_to_say_are_left_out()
    {
        string text = Render(ReportWith());

        Assert.DoesNotContain("Skipped files", text);
        Assert.DoesNotContain("Lines not parsed", text);
        Assert.DoesNotContain("earlier runs", text);
    }

    [Fact]
    public void Items_kept_from_earlier_runs_are_mentioned_when_there_are_some()
    {
        Assert.Contains("3 items from earlier runs kept", Render(ReportWith(keptFromEarlier: 3)));
    }
}
