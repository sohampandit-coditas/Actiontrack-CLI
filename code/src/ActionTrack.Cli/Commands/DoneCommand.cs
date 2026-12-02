using System.CommandLine;
using ActionTrack.Core.Items;
using ActionTrack.Core.Storage;

namespace ActionTrack.Cli.Commands;

/// <summary>`actiontrack done &lt;id&gt;`: marks one item done (REQ-DON-1..3).</summary>
public static class DoneCommand
{
    public static Command Create(GlobalOptions globals, TextWriter output, TextWriter error)
    {
        Argument<string> id = new("id") { Description = "Item id from `list`, e.g. AT-3f9a1c" };

        Command command = new("done", "Mark an item as done");
        command.Arguments.Add(id);
        command.SetAction(parse => Run(parse.GetValue(id)!, globals.OpenDataStore(parse), output, error));
        return command;
    }

    private static int Run(string id, DataStore store, TextWriter output, TextWriter error)
    {
        if (!File.Exists(store.FilePath))
        {
            error.WriteLine($"actiontrack: no data file at {store.FilePath}; run `actiontrack ingest` first");
            return ExitCodes.RuntimeFailure;
        }

        try
        {
            MarkDoneResult result = ItemCompletion.MarkDone(store.Load(), id, DateTimeOffset.UtcNow);
            switch (result.Outcome)
            {
                case MarkDoneOutcome.NotFound:
                    error.WriteLine($"actiontrack: no item with id {id}");
                    return ExitCodes.RuntimeFailure;
                case MarkDoneOutcome.AlreadyDone:
                    output.WriteLine($"{result.Item!.Id} is already done; nothing changed");
                    return ExitCodes.Success;
                case MarkDoneOutcome.Marked:
                    store.Save(result.Items);
                    output.WriteLine($"Marked {result.Item!.Id} done: {OwnerLabel.For(result.Item)}, {result.Item.Task}");
                    return ExitCodes.Success;
                default:
                    throw new InvalidOperationException($"Unhandled outcome {result.Outcome}");
            }
        }
        catch (DataFileException problem)
        {
            error.WriteLine($"actiontrack: {problem.Message}");
            return ExitCodes.RuntimeFailure;
        }
    }
}
