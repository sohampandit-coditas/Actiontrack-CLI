using System.CommandLine;
using System.CommandLine.Parsing;
using System.Globalization;

namespace ActionTrack.Cli;

/// <summary>Reads dates typed as yyyy-mm-dd (REQ-NFR-1).</summary>
public static class CliDates
{
    public const string Format = "yyyy-MM-dd";

    public static bool TryParse(string text, out DateOnly date) =>
        DateOnly.TryParseExact(text.Trim(), Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    /// <summary>An optional date option. A value that is not yyyy-mm-dd becomes a usage error naming the option.</summary>
    public static Option<DateOnly?> CreateOption(string name, string description, bool recursive = false) =>
        new(name)
        {
            Description = description,
            Recursive = recursive,
            CustomParser = result => ParseOrReport(name, result),
        };

    private static DateOnly? ParseOrReport(string optionName, ArgumentResult result)
    {
        string text = result.Tokens.Single().Value;
        if (TryParse(text, out DateOnly date))
        {
            return date;
        }

        result.AddError($"{optionName} must be a date like 2026-10-01, got \"{text}\"");
        return null;
    }
}
