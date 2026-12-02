using System.CommandLine;
using ActionTrack.Core.Storage;
using ActionTrack.Core.Time;

namespace ActionTrack.Cli;

/// <summary>Options every command accepts: where the data file is, and what "today" is (D9, D10).</summary>
public sealed class GlobalOptions
{
    public const string TodayEnvironmentVariable = "ACTIONTRACK_TODAY";
    private const string DefaultDataFile = "actiontrack.json";

    public Option<string> Data { get; } = new("--data")
    {
        Description = $"Path of the items file (default ./{DefaultDataFile})",
        DefaultValueFactory = _ => DefaultDataFile,
        Recursive = true,
    };

    public Option<DateOnly?> Today { get; } = CliDates.CreateOption(
        "--today",
        $"Pretend today is this date, {CliDates.Format} (default: {TodayEnvironmentVariable}, then the system date)",
        recursive: true);

    public DataStore OpenDataStore(ParseResult parse) => new(parse.GetValue(Data)!);

    /// <summary>The clock for this run: --today first, then the environment variable, then the system date.</summary>
    public IClock ResolveClock(ParseResult parse)
    {
        DateOnly? fromOption = parse.GetValue(Today);
        if (fromOption is not null)
        {
            return new FixedClock(fromOption.Value);
        }

        string? fromEnvironment = Environment.GetEnvironmentVariable(TodayEnvironmentVariable);
        if (string.IsNullOrWhiteSpace(fromEnvironment))
        {
            return new SystemClock();
        }

        return CliDates.TryParse(fromEnvironment, out DateOnly date)
            ? new FixedClock(date)
            : throw new UsageException($"{TodayEnvironmentVariable} must be a date like 2026-10-01, got \"{fromEnvironment}\"");
    }
}
