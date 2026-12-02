namespace ActionTrack.Core.People;

/// <summary>A person from the roster. <see cref="Email"/> is null when the roster has none.</summary>
public sealed record Person(string Name, string? Email)
{
    /// <summary>First word of the name; the whole name when it is a single word.</summary>
    public string FirstName => Words[0];

    /// <summary>Everything after the first word, or null for a one-word name.</summary>
    public string? LastName => Words.Length > 1 ? string.Join(' ', Words[1..]) : null;

    private string[] Words => Name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
}
