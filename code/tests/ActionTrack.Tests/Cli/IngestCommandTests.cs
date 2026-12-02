namespace ActionTrack.Tests.Cli;

/// <summary>Covers REQ-ING-3, REQ-ING-8, REQ-NFR-2 through the real command line.</summary>
[Collection(EnvironmentCollection.Name)]
public sealed class IngestCommandTests
{
    [Fact]
    public void Ingest_of_the_sample_folder_succeeds_and_prints_the_summary_AC_ING_3a_and_ING_8()
    {
        using TempFolder work = CliRunner.WorkFolderWithRoster();

        CliResult result = CliRunner.Run("--data", work.File("items.json"), "ingest", TestPaths.NotesFolder);

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("35 .md scanned, 31 read, 4 skipped, 1 other files ignored", result.Output);
        Assert.Contains("109 lines -> 87 items", result.Output);
        Assert.Contains("scratch.md: file is binary", result.Output);
        Assert.Contains("untitled.md: no meeting date found", result.Output);
        Assert.Contains("Lines not parsed (6):", result.Output);
        Assert.Contains("Owner not parsed (1):", result.Output);
        Assert.True(File.Exists(work.File("items.json")));
    }

    [Fact]
    public void A_missing_notes_folder_is_a_runtime_failure_with_exit_code_1()
    {
        using TempFolder work = CliRunner.WorkFolderWithRoster();

        CliResult result = CliRunner.Run("--data", work.File("items.json"), "ingest", work.File("no-such-folder"));

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("notes folder not found", result.Error);
    }

    [Fact]
    public void A_bad_roster_file_is_reported_with_its_name_and_exit_code_1()
    {
        using TempFolder work = new();
        File.WriteAllText(work.File("people.json"), "not json");

        CliResult result = CliRunner.Run("--data", work.File("items.json"), "ingest", TestPaths.NotesFolder);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("people.json", result.Error);
    }

    [Fact]
    public void Without_a_roster_the_run_continues_and_says_owners_are_unknown()
    {
        using TempFolder work = new();

        CliResult result = CliRunner.Run("--data", work.File("items.json"), "ingest", TestPaths.NotesFolder);

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("every owner will be treated as unknown", result.Output);
    }

    [Fact]
    public void An_unknown_command_or_bad_today_value_is_a_usage_error_with_exit_code_2_REQ_NFR_2()
    {
        Assert.Equal(2, CliRunner.Run("frobnicate").ExitCode);
        Assert.Equal(2, CliRunner.Run("--today", "yesterday", "ingest", TestPaths.NotesFolder).ExitCode);
    }

    [Fact]
    public void Help_works_and_exits_0()
    {
        CliResult result = CliRunner.Run("--help");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("ingest", result.Output);
    }
}
