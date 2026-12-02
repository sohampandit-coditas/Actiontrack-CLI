namespace ActionTrack.Tests.Cli;

/// <summary>Covers REQ-LST-1..3 and AC-LST-1..4 through the real command line, on the sample notes.</summary>
[Collection(EnvironmentCollection.Name)]
public sealed class ListCommandTests
{
    private const string WireframesTask = "share updated wireframes";

    private static TempFolder IngestedWorkFolder()
    {
        TempFolder work = CliRunner.WorkFolderWithRoster();
        CliResult ingest = CliRunner.Run("--data", work.File("items.json"), "ingest", TestPaths.NotesFolder);
        Assert.Equal(0, ingest.ExitCode);
        return work;
    }

    private static string[] RowsOf(CliResult result) =>
        result.Output.Split('\n').Select(line => line.TrimEnd('\r')).Where(line => line.StartsWith("AT-", StringComparison.Ordinal)).ToArray();

    private static string WireframesRow(string work, string today) =>
        RowsOf(CliRunner.Run("--data", Path.Combine(work, "items.json"), "--today", today, "list", "--owner", "Anita"))
            .Single(row => row.Contains(WireframesTask, StringComparison.Ordinal));

    [Fact]
    public void An_item_due_today_is_open_and_the_next_day_it_is_overdue_AC_LST_1()
    {
        using TempFolder work = IngestedWorkFolder();

        // "Anita to share updated wireframes by Thursday" from the 2026-09-22 meeting is due 2026-09-24.
        Assert.Contains(" open ", WireframesRow(work.Path, "2026-09-24"));
        Assert.Contains(" overdue ", WireframesRow(work.Path, "2026-09-25"));
    }

    [Fact]
    public void Moving_today_changes_what_is_shown_but_never_changes_the_stored_file_AC_LST_2()
    {
        using TempFolder work = IngestedWorkFolder();
        string before = File.ReadAllText(work.File("items.json"));

        CliResult early = CliRunner.Run("--data", work.File("items.json"), "--today", "2026-09-20", "list", "--status", "overdue");
        CliResult late = CliRunner.Run("--data", work.File("items.json"), "--today", "2026-12-02", "list", "--status", "overdue");

        Assert.True(RowsOf(early).Length < RowsOf(late).Length);
        Assert.Equal(before, File.ReadAllText(work.File("items.json")));
    }

    [Fact]
    public void Items_with_no_owner_and_no_due_date_appear_with_a_dash_AC_LST_3()
    {
        using TempFolder work = IngestedWorkFolder();

        CliResult result = CliRunner.Run("--data", work.File("items.json"), "list");

        string row = RowsOf(result).Single(line => line.Contains("update the CRM notes", StringComparison.Ordinal));
        Assert.Contains("  -  ", row);
        Assert.Contains("(ambiguous)", string.Join('\n', RowsOf(result)));
    }

    [Fact]
    public void Combined_filters_return_only_rows_matching_all_three_AC_LST_4()
    {
        using TempFolder work = IngestedWorkFolder();

        CliResult result = CliRunner.Run(
            "--data", work.File("items.json"), "--today", "2026-12-02", "list",
            "--status", "overdue", "--owner", "Karan", "--due-before", "2026-10-01");

        Assert.Equal(0, result.ExitCode);
        string[] rows = RowsOf(result);
        Assert.NotEmpty(rows);
        Assert.All(rows, row =>
        {
            Assert.Contains(" overdue ", row);
            Assert.Contains("Karan Joshi", row);
            string due = row.Split("  ", StringSplitOptions.RemoveEmptyEntries).Select(cell => cell.Trim()).First(cell => cell.StartsWith("2026-", StringComparison.Ordinal));
            Assert.True(string.CompareOrdinal(due, "2026-10-01") < 0);
        });
    }

    [Fact]
    public void An_invalid_status_or_date_is_a_usage_error_with_exit_code_2()
    {
        using TempFolder work = IngestedWorkFolder();

        Assert.Equal(2, CliRunner.Run("--data", work.File("items.json"), "list", "--status", "finished").ExitCode);
        Assert.Equal(2, CliRunner.Run("--data", work.File("items.json"), "list", "--due-before", "soon").ExitCode);
    }

    [Fact]
    public void Listing_before_any_ingest_says_so_and_exits_1()
    {
        using TempFolder work = new();

        CliResult result = CliRunner.Run("--data", work.File("items.json"), "list");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("run `actiontrack ingest` first", result.Error);
    }

    [Fact]
    public void The_table_ends_with_a_count_and_the_date_it_was_computed_for()
    {
        using TempFolder work = IngestedWorkFolder();

        CliResult result = CliRunner.Run("--data", work.File("items.json"), "--today", "2026-12-02", "list");

        Assert.Contains("87 items (as of 2026-12-02)", result.Output);
    }

    [Fact]
    public void The_today_environment_variable_is_used_when_no_option_is_given()
    {
        using TempFolder work = IngestedWorkFolder();
        string? original = Environment.GetEnvironmentVariable("ACTIONTRACK_TODAY");
        try
        {
            Environment.SetEnvironmentVariable("ACTIONTRACK_TODAY", "2026-10-01");

            CliResult result = CliRunner.Run("--data", work.File("items.json"), "list");

            Assert.Contains("as of 2026-10-01", result.Output);
        }
        finally
        {
            Environment.SetEnvironmentVariable("ACTIONTRACK_TODAY", original);
        }
    }
}
