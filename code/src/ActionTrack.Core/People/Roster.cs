using System.Text.Json;

namespace ActionTrack.Core.People;

/// <summary>Thrown when the roster file cannot be used. The message names the file and the problem.</summary>
public sealed class RosterException(string message) : Exception(message);

/// <summary>Everyone an owner can resolve to, loaded from people.json (REQ-PPL-1).</summary>
public sealed class Roster
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private Roster(IReadOnlyList<Person> people) => People = people;

    public IReadOnlyList<Person> People { get; }

    /// <summary>A roster with nobody in it, used when no roster file exists.</summary>
    public static Roster Empty { get; } = new(Array.Empty<Person>());

    /// <summary>Reads a roster file, or returns <see cref="Empty"/> when the file does not exist. Throws <see cref="RosterException"/> for bad content.</summary>
    public static Roster LoadOrEmpty(string path) =>
        File.Exists(path) ? FromJson(File.ReadAllText(path), path) : Empty;

    /// <summary>Parses roster JSON. Rejects malformed JSON, blank names and duplicate names.</summary>
    public static Roster FromJson(string json, string sourceName = "roster")
    {
        List<RosterEntry>? entries;
        try
        {
            entries = JsonSerializer.Deserialize<List<RosterEntry>>(json, JsonOptions);
        }
        catch (JsonException error)
        {
            throw new RosterException($"{sourceName}: not valid roster JSON ({error.Message})");
        }

        if (entries is null)
        {
            throw new RosterException($"{sourceName}: expected a JSON list of {{ \"name\", \"email\" }} entries");
        }

        return new Roster(ToPeople(entries, sourceName));
    }

    private static List<Person> ToPeople(List<RosterEntry> entries, string sourceName)
    {
        List<Person> people = new();
        foreach (RosterEntry entry in entries)
        {
            string name = (entry.Name ?? string.Empty).Trim();
            if (name.Length == 0)
            {
                throw new RosterException($"{sourceName}: an entry has no name");
            }

            if (people.Any(existing => existing.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            {
                throw new RosterException($"{sourceName}: the name \"{name}\" appears twice");
            }

            string? email = string.IsNullOrWhiteSpace(entry.Email) ? null : entry.Email.Trim();
            people.Add(new Person(name, email));
        }

        return people;
    }

    private sealed record RosterEntry(string? Name, string? Email);
}
