using ActionTrack.Core.People;

namespace ActionTrack.Tests.People;

/// <summary>Covers REQ-PPL-1, REQ-PPL-2, AC-PPL-1a, AC-PPL-2a, AC-PPL-2b, AC-PPL-2c.</summary>
public sealed class PersonResolverTests
{
    private static PersonResolver ResolverFor(string rosterJson) => new(Roster.FromJson(rosterJson));

    private static PersonResolver SampleResolver => new(Roster.LoadOrEmpty(TestPaths.RosterFile));

    [Fact]
    public void A_one_word_roster_name_resolves_by_its_first_name()
    {
        PersonResolver resolver = ResolverFor("""[{ "name": "Meera", "email": "m@x.test" }]""");

        OwnerResolution result = resolver.Resolve("Meera");

        Assert.Equal(OwnerKind.Resolved, result.Kind);
        Assert.Equal("m@x.test", result.Person!.Email);
    }

    [Theory]
    [InlineData("Priya N.", "Priya Nair")]
    [InlineData("Priya N", "Priya Nair")]
    [InlineData("priya s.", "Priya Shah")]
    [InlineData("Rahul M.", "Rahul Mehta")]
    [InlineData("Rahul V.", "Rahul Verma")]
    [InlineData("Priya Shah", "Priya Shah")]
    public void First_name_with_initial_or_full_name_picks_one_person(string ownerText, string expectedName)
    {
        OwnerResolution result = SampleResolver.Resolve(ownerText);

        Assert.Equal(OwnerKind.Resolved, result.Kind);
        Assert.Equal(expectedName, result.Person!.Name);
    }

    [Theory]
    [InlineData("Priya")]
    [InlineData("Rahul")]
    [InlineData("priya")]
    public void Bare_first_name_shared_by_two_people_is_ambiguous(string ownerText)
    {
        OwnerResolution result = SampleResolver.Resolve(ownerText);

        Assert.Equal(OwnerKind.Ambiguous, result.Kind);
        Assert.Null(result.Person);
    }

    [Theory]
    [InlineData("Karan", "Karan Joshi")]
    [InlineData("anita", "Anita Desai")]
    [InlineData("Sam", "Sam Okafor")]
    public void Bare_first_name_held_by_one_person_resolves(string ownerText, string expectedName)
    {
        OwnerResolution result = SampleResolver.Resolve(ownerText);

        Assert.Equal(OwnerKind.Resolved, result.Kind);
        Assert.Equal(expectedName, result.Person!.Name);
    }

    [Theory]
    [InlineData("Zed")]
    [InlineData("Priya X.")]
    [InlineData("Karan Smith")]
    public void A_name_nobody_in_the_roster_has_is_unknown_and_kept_as_written(string ownerText)
    {
        OwnerResolution result = SampleResolver.Resolve(ownerText);

        Assert.Equal(OwnerKind.Unknown, result.Kind);
        Assert.Equal(ownerText, result.OwnerText);
    }

    [Fact]
    public void An_initial_shared_by_two_people_with_the_same_first_name_is_ambiguous()
    {
        PersonResolver resolver = ResolverFor("""
            [{ "name": "Sam Nolan" }, { "name": "Sam Novak" }]
            """);

        Assert.Equal(OwnerKind.Ambiguous, resolver.Resolve("Sam N.").Kind);
    }

    [Fact]
    public void With_an_empty_roster_every_owner_is_unknown()
    {
        OwnerResolution result = new PersonResolver(Roster.Empty).Resolve("Priya");

        Assert.Equal(OwnerKind.Unknown, result.Kind);
    }
}
