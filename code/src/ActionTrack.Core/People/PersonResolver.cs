using System.Text.RegularExpressions;

namespace ActionTrack.Core.People;

/// <summary>Maps the owner text from a note to a roster person, flagging name clashes instead of guessing (REQ-PPL-2, D6).</summary>
public sealed partial class PersonResolver(Roster roster)
{
    /// <summary>Tries full name, then "First N.", then bare first name. Comparisons ignore case.</summary>
    public OwnerResolution Resolve(string ownerText)
    {
        string text = ownerText.Trim();

        Person? fullNameMatch = roster.People.FirstOrDefault(person => SameText(person.Name, text));
        if (fullNameMatch is not null)
        {
            return new OwnerResolution(OwnerKind.Resolved, text, fullNameMatch);
        }

        Match initialForm = FirstNameAndInitial().Match(text);
        if (initialForm.Success)
        {
            return FromCandidates(text, MatchByInitial(initialForm.Groups["first"].Value, initialForm.Groups["initial"].Value));
        }

        return FromCandidates(text, roster.People.Where(person => SameText(person.FirstName, text)).ToList());
    }

    private List<Person> MatchByInitial(string firstName, string initial) =>
        roster.People
            .Where(person => SameText(person.FirstName, firstName)
                && person.LastName is { } lastName
                && lastName.StartsWith(initial, StringComparison.OrdinalIgnoreCase))
            .ToList();

    private static OwnerResolution FromCandidates(string text, List<Person> candidates) => candidates.Count switch
    {
        0 => new OwnerResolution(OwnerKind.Unknown, text, null),
        1 => new OwnerResolution(OwnerKind.Resolved, text, candidates[0]),
        _ => new OwnerResolution(OwnerKind.Ambiguous, text, null),
    };

    private static bool SameText(string left, string right) => left.Equals(right, StringComparison.OrdinalIgnoreCase);

    [GeneratedRegex(@"^(?<first>\S+)\s+(?<initial>\p{L})\.?$")]
    private static partial Regex FirstNameAndInitial();
}
