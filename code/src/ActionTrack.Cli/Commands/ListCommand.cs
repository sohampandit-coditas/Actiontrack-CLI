using System.CommandLine;
using ActionTrack.Core.Items;
using ActionTrack.Core.Reporting;
using ActionTrack.Core.Storage;

namespace ActionTrack.Cli.Commands;

/// <summary>`actiontrack list`: shows items with optional filters (REQ-LST-1..3).</summary>
public static class ListCommand
{
    private static readonly string[] StatusNames = ["open", "done", "overdue"];

    public static Command Create(GlobalOptions globals, TextWriter output, TextWriter error)
    {
        Option<string?> owner = new("--owner") { Description = "Only items for this person (full name, first name, or as written in the notes)" };
        Option<string?> status = new("--status") { Description = "Only items with this status" };
        status.AcceptOnlyFromAmong(StatusNames);
        Option<DateOnly?> dueBefore = CliDates.CreateOption("--due-before", $"Only items due before this date, {CliDates.Format}");

        Command command = new("list", "Show action items");
        command.Options.Add(owner);
        command.Options.Add(status);
        command.Options.Add(dueBefore);
        command.SetAction(parse =>
        {
            ItemFilter filter = new(parse.GetValue(owner), ParseStatus(parse.GetValue(status)), parse.GetValue(dueBefore));
            return Run(filter, globals.OpenDataStore(parse), globals.ResolveClock(parse).Today, output, error);
        });
        return command;
    }

    private static ItemStatus? ParseStatus(string? text) =>
        text is null ? null : Enum.Parse<ItemStatus>(text, ignoreCase: true);

    private static int Run(ItemFilter filter, DataStore store, DateOnly today, TextWriter output, TextWriter error)
    {
        if (!File.Exists(store.FilePath))
        {
            error.WriteLine($"actiontrack: no data file at {store.FilePath}; run `actiontrack ingest` first");
            return ExitCodes.RuntimeFailure;
        }

        try
        {
            ListTableWriter.Write(output, ItemQuery.Apply(store.Load(), filter, today), today);
            return ExitCodes.Success;
        }
        catch (DataFileException problem)
        {
            error.WriteLine($"actiontrack: {problem.Message}");
            return ExitCodes.RuntimeFailure;
        }
    }
}
