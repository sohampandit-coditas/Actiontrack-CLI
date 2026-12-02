using System.Text.RegularExpressions;
using ActionTrack.Tests.Followup;

namespace ActionTrack.Tests.Cli;

/// <summary>Covers REQ-NFR-1, NFR-2, NFR-4, NFR-5: all four commands on the full sample folder, start to finish.</summary>
[Collection(EnvironmentCollection.Name)]
public sealed class CliEndToEndTests
{
    private const string Today = "2026-12-02";

    [Fact]
    public void All_four_commands_run_in_order_on_the_sample_folder_without_failing_REQ_NFR_4()
    {
        using TempFolder work = CliRunner.WorkFolderWithRoster();
        string data = work.File("items.json");
        RecordingDraftClient gmail = new();

        CliResult ingest = CliRunner.Run("--data", data, "ingest", TestPaths.NotesFolder);
        CliResult list = CliRunner.Run("--data", data, "--today", Today, "list");
        string firstId = list.Output.Split('\n').First(line => line.StartsWith("AT-", StringComparison.Ordinal)).Split(' ')[0];
        CliResult done = CliRunner.Run("--data", data, "done", firstId);
        CliResult followup = CliRunner.RunWith(() => gmail, "--data", data, "--today", Today, "followup");

        Assert.Equal([0, 0, 0, 0], new[] { ingest.ExitCode, list.ExitCode, done.ExitCode, followup.ExitCode });
        Assert.All(new[] { ingest, list, done, followup }, result => Assert.Equal(string.Empty, result.Error));
        Assert.NotEmpty(gmail.Drafts);
    }

    [Fact]
    public void Every_date_printed_by_list_is_in_year_month_day_form_REQ_NFR_1()
    {
        using TempFolder work = CliRunner.WorkFolderWithRoster();
        CliRunner.Run("--data", work.File("items.json"), "ingest", TestPaths.NotesFolder);

        CliResult list = CliRunner.Run("--data", work.File("items.json"), "--today", Today, "list");

        Assert.DoesNotMatch(@"\b\d{1,2}/\d{1,2}/\d{2,4}\b", list.Output);
        Assert.Matches(@"\b2026-\d{2}-\d{2}\b", list.Output);
    }

    [Fact]
    public void The_same_data_and_today_give_identical_list_and_followup_output_REQ_NFR_5()
    {
        using TempFolder work = CliRunner.WorkFolderWithRoster();
        CliRunner.Run("--data", work.File("items.json"), "ingest", TestPaths.NotesFolder);

        string[] listRuns = Enumerable.Range(0, 2).Select(_ => CliRunner.Run("--data", work.File("items.json"), "--today", Today, "list").Output).ToArray();
        string[] mailRuns = Enumerable.Range(0, 2).Select(_ => CliRunner.Run("--data", work.File("items.json"), "--today", Today, "followup", "--dry-run").Output).ToArray();

        Assert.Equal(listRuns[0], listRuns[1]);
        Assert.Equal(mailRuns[0], mailRuns[1]);
    }

    [Theory]
    [InlineData("ingest", "--roster")]
    [InlineData("list", "--due-before")]
    [InlineData("done", "id")]
    [InlineData("followup", "--dry-run")]
    public void Each_command_has_help_that_exits_0_and_names_its_options(string command, string expected)
    {
        CliResult result = CliRunner.Run(command, "--help");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains(expected, result.Output);
    }

    [Fact]
    public void The_follow_up_help_says_it_never_sends()
    {
        Assert.Contains("never sends", CliRunner.Run("followup", "--help").Output);
    }

    [Fact]
    public void Running_with_no_command_is_a_usage_error_REQ_NFR_2()
    {
        Assert.Equal(2, CliRunner.Run().ExitCode);
    }

    [Fact]
    public void A_bad_today_value_in_the_environment_is_a_usage_error_naming_the_variable()
    {
        using TempFolder work = CliRunner.WorkFolderWithRoster();
        CliRunner.Run("--data", work.File("items.json"), "ingest", TestPaths.NotesFolder);
        string? original = Environment.GetEnvironmentVariable("ACTIONTRACK_TODAY");
        try
        {
            Environment.SetEnvironmentVariable("ACTIONTRACK_TODAY", "tomorrow-ish");

            CliResult result = CliRunner.Run("--data", work.File("items.json"), "list");

            Assert.Equal(2, result.ExitCode);
            Assert.Contains("ACTIONTRACK_TODAY", result.Error);
        }
        finally
        {
            Environment.SetEnvironmentVariable("ACTIONTRACK_TODAY", original);
        }
    }
}
