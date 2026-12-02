using System.Security.Cryptography;
using ActionTrack.Core.Ingest;
using ActionTrack.Core.Items;
using ActionTrack.Core.People;
using ActionTrack.Core.Storage;

namespace ActionTrack.Tests.Ingest;

/// <summary>
/// Covers REQ-ING-1..8 and REQ-STO-3 on the 36 sample files. The totals (109 lines, 87 items, 31 ambiguous)
/// were checked with a separate re-implementation, not copied from this program's output.
/// </summary>
public sealed class IngestServiceTests
{
    private static readonly Roster SampleRoster = Roster.LoadOrEmpty(TestPaths.RosterFile);

    private static IngestOutcome IngestSample(IReadOnlyList<ActionItem>? existing = null) =>
        new IngestService().Ingest(TestPaths.NotesFolder, SampleRoster, existing ?? []);

    private static ActionItem ItemWithTask(IngestOutcome outcome, string taskPart) =>
        outcome.ItemsToStore.Single(item => item.Task.Contains(taskPart, StringComparison.Ordinal));

    [Fact]
    public void Four_malformed_notes_are_skipped_with_reasons_and_the_run_completes_AC_ING_3a()
    {
        IngestReport report = IngestSample().Report;

        Assert.Equal(
            ["2026-09-09-notes-final-v2.md", "2026-10-03-sales-pipeline.md", "scratch.md", "untitled.md"],
            report.Skipped.Select(skipped => skipped.File));
        Assert.All(report.Skipped, skipped => Assert.False(string.IsNullOrWhiteSpace(skipped.Reason)));
    }

    [Fact]
    public void The_txt_file_is_ignored_not_reported_as_malformed_AC_ING_1a()
    {
        IngestReport report = IngestSample().Report;

        Assert.Equal(35, report.FilesScanned);
        Assert.Equal(31, report.FilesIngested);
        Assert.Equal(1, report.FilesIgnored);
        Assert.DoesNotContain(report.Skipped, skipped => skipped.File.EndsWith(".txt", StringComparison.Ordinal));
    }

    [Fact]
    public void Lines_found_items_and_owner_groups_match_the_independently_checked_totals()
    {
        IngestReport report = IngestSample().Report;

        Assert.Equal(109, report.LinesFound);
        Assert.Equal(87, report.ItemsInRun);
        Assert.Equal(22, report.DuplicateLinesMerged);
        Assert.Equal(87, report.ItemsNew);
        Assert.Equal(31, report.ItemsAmbiguousOwner);
        Assert.Equal(6, report.ItemsNoOwner);
        Assert.Equal(2, report.ItemsUnknownOwner);
    }

    [Fact]
    public void Six_lines_are_reported_as_not_parsed_AC_ING_4d()
    {
        IReadOnlyList<FlaggedLine> notParsed = IngestSample().Report.NotParsed;

        Assert.Equal(6, notParsed.Count);
        Assert.Equal(4, notParsed.Count(line => line.File == "2026-09-30-q4-offsite.md"));
        Assert.Equal(2, notParsed.Count(line => line.File == "2026-10-02-finance-sync.md"));
    }

    [Fact]
    public void The_at_anita_line_is_reported_as_owner_not_parsed_AC_ING_5b()
    {
        FlaggedLine line = Assert.Single(IngestSample().Report.OwnerNotParsed);

        Assert.Equal("2026-09-18-design-review.md", line.File);
        Assert.StartsWith("@anita:", line.Text);
    }

    [Fact]
    public void The_quoted_refund_line_adds_no_second_mention_AC_ING_4a()
    {
        ActionItem refund = ItemWithTask(IngestSample(), "refund affected customers");

        Assert.Single(refund.Mentions);
        Assert.Null(refund.DueDate);
    }

    [Fact]
    public void Staging_setup_ticked_in_a_later_note_is_one_done_item_AC_ING_6a()
    {
        ActionItem staging = ItemWithTask(IngestSample(), "set up the staging environment");

        Assert.True(staging.IsDone);
        Assert.Equal(["2026-09-01-quote-portal-kickoff.md", "2026-09-08-quote-portal-weekly.md"], staging.Mentions.Select(mention => mention.File));
    }

    [Fact]
    public void A_line_ticked_only_once_is_stored_as_done_AC_ING_6b()
    {
        ActionItem accountNotes = ItemWithTask(IngestSample(), "update the Acme account notes");

        Assert.True(accountNotes.IsDone);
        Assert.Equal("Lena Fischer", accountNotes.PersonName);
    }

    [Fact]
    public void Cloud_budget_repeated_three_times_takes_the_friday_after_the_second_meeting_as_due_date_AC_DUP_2a()
    {
        ActionItem budget = ItemWithTask(IngestSample(), "confirm cloud budget with finance");

        Assert.Equal(3, budget.Mentions.Count);
        Assert.Equal(new DateOnly(2026, 9, 18), budget.DueDate);
        Assert.True(budget.IsDone);
    }

    [Fact]
    public void The_nested_offsite_item_is_stored_AC_ING_4c()
    {
        ActionItem nested = ItemWithTask(IngestSample(), "validate targets against the budget");

        Assert.Equal("Karan Joshi", nested.PersonName);
        Assert.Equal(new DateOnly(2026, 10, 5), nested.DueDate);
    }

    [Fact]
    public void Running_ingest_never_changes_the_notes_folder_REQ_NFR_3()
    {
        string before = HashOfFolder(TestPaths.NotesFolder);

        IngestSample();

        Assert.Equal(before, HashOfFolder(TestPaths.NotesFolder));
    }

    [Fact]
    public void Ingesting_twice_gives_the_same_stored_file_REQ_NFR_5()
    {
        using TempFolder folder = new();
        DataStore store = new(folder.File("first.json"));
        store.Save(IngestSample().ItemsToStore);

        DataStore secondStore = new(folder.File("second.json"));
        secondStore.Save(IngestSample(store.Load()).ItemsToStore);

        Assert.Equal(File.ReadAllText(store.FilePath), File.ReadAllText(secondStore.FilePath));
    }

    [Fact]
    public void A_done_mark_from_the_done_command_survives_the_next_ingest_AC_ING_7a()
    {
        ActionItem open = IngestSample().ItemsToStore.First(item => !item.IsDone);
        DateTimeOffset markedAt = new(2026, 12, 2, 9, 0, 0, TimeSpan.Zero);
        IReadOnlyList<ActionItem> stored = [open with { CliDoneAt = markedAt }];

        IngestOutcome second = IngestSample(stored);

        Assert.Equal(markedAt, second.ItemsToStore.Single(item => item.Id == open.Id).CliDoneAt);
    }

    [Fact]
    public void Items_whose_notes_are_gone_are_kept_unchanged_REQ_STO_3()
    {
        ActionItem orphan = new("AT-000000", "Zed", OwnerKind.Unknown, null, "an old task", null, null,
            [new Mention("deleted.md", new DateOnly(2026, 1, 1), false, null)], false, null);

        IngestOutcome outcome = IngestSample([orphan]);

        Assert.Contains(outcome.ItemsToStore, item => item.Id == "AT-000000" && item.Task == "an old task");
        Assert.Equal(1, outcome.Report.ItemsKeptFromEarlierRuns);
    }

    [Fact]
    public void A_folder_with_no_notes_gives_an_empty_result_without_error()
    {
        using TempFolder folder = new();

        IngestOutcome outcome = new IngestService().Ingest(folder.Path, SampleRoster, []);

        Assert.Empty(outcome.ItemsToStore);
        Assert.Equal(0, outcome.Report.FilesScanned);
    }

    private static string HashOfFolder(string folder)
    {
        IEnumerable<string> parts = Directory.GetFiles(folder)
            .OrderBy(path => path, StringComparer.Ordinal)
            .Select(path => $"{Path.GetFileName(path)}:{Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)))}");
        return string.Join("\n", parts);
    }
}
