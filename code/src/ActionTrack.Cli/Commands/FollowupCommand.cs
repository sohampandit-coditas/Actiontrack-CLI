using System.CommandLine;
using ActionTrack.Core.Followup;
using ActionTrack.Core.People;
using ActionTrack.Core.Reporting;
using ActionTrack.Core.Storage;

namespace ActionTrack.Cli.Commands;

/// <summary>`actiontrack followup`: one draft email per owner with open or overdue items. Never sends (REQ-FUP-1..7).</summary>
public static class FollowupCommand
{
    private const string DefaultRosterFile = "people.json";

    public static Command Create(GlobalOptions globals, TextWriter output, TextWriter error, Func<IDraftClient> createGmailClient)
    {
        Option<string?> owner = new("--owner") { Description = "Only this person (full name or first name)" };
        Option<bool> dryRun = new("--dry-run") { Description = "Print the emails without contacting Gmail" };
        Option<string?> roster = new("--roster") { Description = $"People file (default {DefaultRosterFile} beside the items file)" };

        Command command = new("followup", "Draft a follow-up email per owner in Gmail (drafts only, never sends)");
        command.Options.Add(owner);
        command.Options.Add(dryRun);
        command.Options.Add(roster);
        command.SetAction((parse, cancellationToken) => RunAsync(
            globals.OpenDataStore(parse),
            parse.GetValue(roster),
            parse.GetValue(owner),
            parse.GetValue(dryRun),
            globals.ResolveClock(parse).Today,
            createGmailClient,
            output,
            error,
            cancellationToken));
        return command;
    }

    private static async Task<int> RunAsync(
        DataStore store,
        string? rosterPath,
        string? ownerFilter,
        bool dryRun,
        DateOnly today,
        Func<IDraftClient> createGmailClient,
        TextWriter output,
        TextWriter error,
        CancellationToken cancellationToken)
    {
        if (!File.Exists(store.FilePath))
        {
            error.WriteLine($"actiontrack: no data file at {store.FilePath}; run `actiontrack ingest` first");
            return ExitCodes.RuntimeFailure;
        }

        try
        {
            string rosterFile = rosterPath ?? Path.Combine(Path.GetDirectoryName(Path.GetFullPath(store.FilePath))!, DefaultRosterFile);
            Roster roster = Roster.LoadOrEmpty(rosterFile);
            IDraftClient client = dryRun ? new DryRunDraftClient(output) : createGmailClient();
            try
            {
                FollowupReport report = await new FollowupService(client).RunAsync(store.Load(), roster, today, ownerFilter, cancellationToken);
                FollowupReportWriter.Write(output, report, dryRun ? "previewed (dry run)" : "drafted");
                return report.AnyFailed ? ExitCodes.RuntimeFailure : ExitCodes.Success;
            }
            finally
            {
                if (client is IAsyncDisposable connection)
                {
                    await connection.DisposeAsync();
                }
            }
        }
        catch (Exception problem) when (problem is RosterException or DataFileException or DraftClientUnavailableException)
        {
            error.WriteLine($"actiontrack: {problem.Message}");
            return ExitCodes.RuntimeFailure;
        }
    }
}
