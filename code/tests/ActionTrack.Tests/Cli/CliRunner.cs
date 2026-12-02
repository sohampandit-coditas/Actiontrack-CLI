using ActionTrack.Cli;
using ActionTrack.Core.Followup;

namespace ActionTrack.Tests.Cli;

/// <summary>What one in-process run of the CLI printed and returned.</summary>
internal sealed record CliResult(int ExitCode, string Output, string Error);

/// <summary>Runs the CLI inside the test process with captured output.</summary>
internal static class CliRunner
{
    public static CliResult Run(params string[] args) => RunWith(null, args);

    /// <summary>Runs with a stand-in for the Gmail connection, so no test ever contacts Gmail.</summary>
    public static CliResult RunWith(Func<IDraftClient>? createGmailClient, params string[] args)
    {
        StringWriter output = new();
        StringWriter error = new();
        int exitCode = CliApp.Run(args, output, error, createGmailClient);
        return new CliResult(exitCode, output.ToString(), error.ToString());
    }

    /// <summary>A temp folder holding people.json, ready for `--data` pointing inside it.</summary>
    public static TempFolder WorkFolderWithRoster()
    {
        TempFolder folder = new();
        File.Copy(TestPaths.RosterFile, folder.File("people.json"));
        return folder;
    }
}
