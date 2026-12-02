using System.CommandLine;
using ActionTrack.Cli.Commands;
using ActionTrack.Core.Followup;
using ActionTrack.Gmail;

namespace ActionTrack.Cli;

/// <summary>Builds the command tree and runs it. Takes the output writers and the Gmail client factory so tests can substitute them.</summary>
public static class CliApp
{
    public static int Run(string[] args, TextWriter output, TextWriter error, Func<IDraftClient>? createGmailClient = null)
    {
        GlobalOptions globals = new();
        RootCommand root = new("Track action items from meeting notes. Drafts follow-up emails; never sends them.");
        root.Options.Add(globals.Data);
        root.Options.Add(globals.Today);
        root.Subcommands.Add(IngestCommand.Create(globals, output, error));
        root.Subcommands.Add(ListCommand.Create(globals, output, error));
        root.Subcommands.Add(DoneCommand.Create(globals, output, error));
        root.Subcommands.Add(FollowupCommand.Create(globals, output, error, createGmailClient ?? (() => GmailDraftClient.FromEnvironment(error))));

        ParseResult parse = root.Parse(args);
        if (parse.Errors.Count > 0)
        {
            foreach (var problem in parse.Errors)
            {
                error.WriteLine($"actiontrack: {problem.Message}");
            }

            error.WriteLine("Run with --help for usage.");
            return ExitCodes.UsageError;
        }

        try
        {
            // The library's own exception handler would turn every exception into exit code 1, hiding usage errors (exit 2).
            return parse.Invoke(new InvocationConfiguration { Output = output, Error = error, EnableDefaultExceptionHandler = false });
        }
        catch (UsageException problem)
        {
            error.WriteLine($"actiontrack: {problem.Message}");
            return ExitCodes.UsageError;
        }
        catch (Exception problem)
        {
            // Last resort so a bug shows one readable line, not a stack trace (REQ-NFR-4).
            error.WriteLine($"actiontrack: unexpected error ({problem.GetType().Name}): {problem.Message}");
            return ExitCodes.RuntimeFailure;
        }
    }
}
