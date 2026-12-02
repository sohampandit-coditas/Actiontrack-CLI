namespace ActionTrack.Tests.Cli;

/// <summary>Covers REQ-DON-1..3 and AC-ING-7a through the real command line.</summary>
public sealed class DoneCommandTests
{
    private static TempFolder IngestedWorkFolder()
    {
        TempFolder work = CliRunner.WorkFolderWithRoster();
        Assert.Equal(0, CliRunner.Run("--data", work.File("items.json"), "ingest", TestPaths.NotesFolder).ExitCode);
        return work;
    }

    /// <summary>The id of the first overdue Karan item on 2026-12-02, read from the list output.</summary>
    private static string FirstOverdueKaranId(TempFolder work)
    {
        CliResult list = CliRunner.Run("--data", work.File("items.json"), "--today", "2026-12-02", "list", "--owner", "Karan", "--status", "overdue");
        return list.Output.Split('\n').First(line => line.StartsWith("AT-", StringComparison.Ordinal)).Split(' ')[0];
    }

    [Fact]
    public void Done_marks_the_item_and_list_then_shows_it_as_done_REQ_DON_1()
    {
        using TempFolder work = IngestedWorkFolder();
        string id = FirstOverdueKaranId(work);

        CliResult done = CliRunner.Run("--data", work.File("items.json"), "done", id);
        CliResult after = CliRunner.Run("--data", work.File("items.json"), "--today", "2026-12-02", "list", "--status", "done");

        Assert.Equal(0, done.ExitCode);
        Assert.Contains($"Marked {id} done", done.Output);
        Assert.Contains(after.Output.Split('\n'), line => line.StartsWith(id, StringComparison.Ordinal));
    }

    [Fact]
    public void A_done_mark_survives_ingesting_again_AC_ING_7a()
    {
        using TempFolder work = IngestedWorkFolder();
        string id = FirstOverdueKaranId(work);
        CliRunner.Run("--data", work.File("items.json"), "done", id);

        CliRunner.Run("--data", work.File("items.json"), "ingest", TestPaths.NotesFolder);
        CliResult after = CliRunner.Run("--data", work.File("items.json"), "--today", "2026-12-02", "list", "--status", "done");

        Assert.Contains(after.Output.Split('\n'), line => line.StartsWith(id, StringComparison.Ordinal));
    }

    [Fact]
    public void An_unknown_id_exits_1_and_leaves_the_file_unchanged_REQ_DON_2()
    {
        using TempFolder work = IngestedWorkFolder();
        string before = File.ReadAllText(work.File("items.json"));

        CliResult result = CliRunner.Run("--data", work.File("items.json"), "done", "AT-nothere");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("no item with id AT-nothere", result.Error);
        Assert.Equal(before, File.ReadAllText(work.File("items.json")));
    }

    [Fact]
    public void Marking_done_twice_exits_0_the_second_time_and_changes_nothing_REQ_DON_2()
    {
        using TempFolder work = IngestedWorkFolder();
        string id = FirstOverdueKaranId(work);
        CliRunner.Run("--data", work.File("items.json"), "done", id);
        string afterFirst = File.ReadAllText(work.File("items.json"));

        CliResult second = CliRunner.Run("--data", work.File("items.json"), "done", id);

        Assert.Equal(0, second.ExitCode);
        Assert.Contains("already done", second.Output);
        Assert.Equal(afterFirst, File.ReadAllText(work.File("items.json")));
    }

    [Fact]
    public void The_id_may_be_typed_in_any_case_REQ_DON_3()
    {
        using TempFolder work = IngestedWorkFolder();
        string id = FirstOverdueKaranId(work);

        CliResult result = CliRunner.Run("--data", work.File("items.json"), "done", id.ToUpperInvariant());

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Marked", result.Output);
    }

    [Fact]
    public void Done_before_any_ingest_exits_1_with_a_hint()
    {
        using TempFolder work = new();

        CliResult result = CliRunner.Run("--data", work.File("items.json"), "done", "AT-aaaaaa");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("run `actiontrack ingest` first", result.Error);
    }

    [Fact]
    public void Done_without_an_id_is_a_usage_error_with_exit_code_2()
    {
        Assert.Equal(2, CliRunner.Run("done").ExitCode);
    }
}
