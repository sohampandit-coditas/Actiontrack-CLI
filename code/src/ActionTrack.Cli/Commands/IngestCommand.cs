using System.CommandLine;
using ActionTrack.Core.Ingest;
using ActionTrack.Core.Items;
using ActionTrack.Core.People;
using ActionTrack.Core.Reporting;
using ActionTrack.Core.Storage;

namespace ActionTrack.Cli.Commands;

/// <summary>`actiontrack ingest [folder]`: reads the notes, stores the items, prints a summary (REQ-ING-1..8).</summary>
public static class IngestCommand
{
    private const string DefaultNotesFolder = "notes";
    private const string DefaultRosterFile = "people.json";

    public static Command Create(GlobalOptions globals, TextWriter output, TextWriter error)
    {
        Argument<string> folder = new("folder")
        {
            Description = $"Folder holding the .md notes (default ./{DefaultNotesFolder})",
            Arity = ArgumentArity.ZeroOrOne,
            DefaultValueFactory = _ => DefaultNotesFolder,
        };
        Option<string?> roster = new("--roster")
        {
            Description = $"People file (default {DefaultRosterFile} beside the items file)",
        };

        Command command = new("ingest", "Read meeting notes and store their action items");
        command.Arguments.Add(folder);
        command.Options.Add(roster);
        command.SetAction(parse => Run(parse.GetValue(folder)!, parse.GetValue(roster), globals.OpenDataStore(parse), output, error));
        return command;
    }

    private static int Run(string notesFolder, string? rosterPath, DataStore store, TextWriter output, TextWriter error)
    {
        if (!Directory.Exists(notesFolder))
        {
            error.WriteLine($"actiontrack: notes folder not found: {notesFolder}");
            return ExitCodes.RuntimeFailure;
        }

        try
        {
            string rosterFile = rosterPath ?? Path.Combine(Path.GetDirectoryName(Path.GetFullPath(store.FilePath))!, DefaultRosterFile);
            Roster roster = Roster.LoadOrEmpty(rosterFile);
            if (roster.People.Count == 0)
            {
                output.WriteLine($"No people found at {rosterFile}: every owner will be treated as unknown.");
            }

            IngestOutcome outcome = new IngestService().Ingest(Path.GetFullPath(notesFolder), roster, store.Load());
            store.Save(outcome.ItemsToStore);
            IngestReportWriter.Write(output, outcome.Report);
            return ExitCodes.Success;
        }
        catch (Exception problem) when (problem is RosterException or DataFileException)
        {
            error.WriteLine($"actiontrack: {problem.Message}");
            return ExitCodes.RuntimeFailure;
        }
    }
}
