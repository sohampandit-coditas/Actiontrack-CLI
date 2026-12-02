using ActionTrack.Core.Followup;
using ActionTrack.Tests.Followup;

namespace ActionTrack.Tests.Cli;

/// <summary>Covers REQ-FUP-1, 2, 5, 6, 7 through the real command line on the sample notes. Gmail is always a stand-in.</summary>
[Collection(EnvironmentCollection.Name)]
public sealed class FollowupCommandTests
{
    private const string Today = "2026-10-01";

    private static TempFolder IngestedWorkFolder()
    {
        TempFolder work = CliRunner.WorkFolderWithRoster();
        Assert.Equal(0, CliRunner.Run("--data", work.File("items.json"), "ingest", TestPaths.NotesFolder).ExitCode);
        return work;
    }

    private static IDraftClient GmailMustNotBeUsed() => throw new InvalidOperationException("Gmail was contacted");

    [Fact]
    public void Dry_run_prints_the_emails_and_never_asks_for_a_Gmail_connection_REQ_FUP_5()
    {
        using TempFolder work = IngestedWorkFolder();

        CliResult result = CliRunner.RunWith(GmailMustNotBeUsed, "--data", work.File("items.json"), "--today", Today, "followup", "--dry-run", "--owner", "Karan");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("To: karan.joshi@example.test", result.Output);
        Assert.Contains("Subject: Action items: 2 overdue, 7 open", result.Output);
        Assert.Contains("Hi Karan,", result.Output);
        Assert.Contains("1 previewed (dry run), 0 failed", result.Output);
    }

    [Fact]
    public void A_real_run_saves_one_draft_per_resolved_owner_with_open_items_REQ_FUP_1_and_7()
    {
        using TempFolder work = IngestedWorkFolder();
        RecordingDraftClient gmail = new();

        CliResult result = CliRunner.RunWith(() => gmail, "--data", work.File("items.json"), "--today", Today, "followup");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(7, gmail.Drafts.Count);
        Assert.All(gmail.Drafts, draft => Assert.EndsWith("@example.test", draft.To));
        Assert.Contains("7 drafted, 0 failed", result.Output);
        Assert.Contains("Karan Joshi <karan.joshi@example.test>: 9 items, draft draft-", result.Output);
    }

    [Fact]
    public void Ambiguous_owners_are_listed_as_needing_resolution_and_get_no_email_AC_FUP_2a()
    {
        using TempFolder work = IngestedWorkFolder();
        RecordingDraftClient gmail = new();

        CliResult result = CliRunner.RunWith(() => gmail, "--data", work.File("items.json"), "--today", Today, "followup");

        Assert.Contains("need owner resolution (ambiguous: Rahul, Priya)", result.Output);
        Assert.DoesNotContain(gmail.Drafts, draft => draft.To.StartsWith("rahul", StringComparison.Ordinal));
    }

    [Fact]
    public void One_failed_draft_gives_exit_code_1_and_the_other_drafts_are_still_saved_REQ_FUP_6()
    {
        using TempFolder work = IngestedWorkFolder();
        RecordingDraftClient gmail = new(failForRecipient: "karan.joshi@example.test");

        CliResult result = CliRunner.RunWith(() => gmail, "--data", work.File("items.json"), "--today", Today, "followup");

        Assert.Equal(1, result.ExitCode);
        Assert.Equal(6, gmail.Drafts.Count);
        Assert.Contains("FAILED: simulated Gmail failure", result.Output);
    }

    [Fact]
    public void A_missing_Gmail_setup_is_reported_with_exit_code_1_and_no_emails_are_lost_silently()
    {
        using TempFolder work = IngestedWorkFolder();

        CliResult result = CliRunner.RunWith(
            () => throw new DraftClientUnavailableException("set ACTIONTRACK_GOOGLE_CLIENT_ID"),
            "--data", work.File("items.json"), "followup");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("set ACTIONTRACK_GOOGLE_CLIENT_ID", result.Error);
    }

    [Fact]
    public void Followup_before_any_ingest_exits_1_with_a_hint()
    {
        using TempFolder work = new();

        CliResult result = CliRunner.Run("--data", work.File("items.json"), "followup", "--dry-run");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("run `actiontrack ingest` first", result.Error);
    }

    [Fact]
    public void Done_items_are_not_followed_up()
    {
        using TempFolder work = IngestedWorkFolder();
        CliResult before = CliRunner.Run("--data", work.File("items.json"), "--today", Today, "followup", "--dry-run", "--owner", "Karan");
        string firstOverdueTask = "Send the vendor invoice list";
        Assert.Contains(firstOverdueTask, before.Output);
        string id = CliRunner.Run("--data", work.File("items.json"), "--today", Today, "list", "--owner", "Karan", "--status", "overdue")
            .Output.Split('\n').First(line => line.StartsWith("AT-", StringComparison.Ordinal)).Split(' ')[0];
        CliRunner.Run("--data", work.File("items.json"), "done", id);

        CliResult after = CliRunner.Run("--data", work.File("items.json"), "--today", Today, "followup", "--dry-run", "--owner", "Karan");

        Assert.DoesNotContain(firstOverdueTask, after.Output);
    }
}
