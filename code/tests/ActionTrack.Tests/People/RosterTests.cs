using ActionTrack.Core.People;

namespace ActionTrack.Tests.People;

/// <summary>Covers REQ-PPL-1 loading rules.</summary>
public sealed class RosterTests
{
    [Fact]
    public void The_fixture_roster_loads_nine_people()
    {
        Roster roster = Roster.LoadOrEmpty(TestPaths.RosterFile);

        Assert.Equal(9, roster.People.Count);
    }

    [Fact]
    public void A_missing_roster_file_gives_an_empty_roster()
    {
        Roster roster = Roster.LoadOrEmpty(Path.Combine(AppContext.BaseDirectory, "no-such-people.json"));

        Assert.Empty(roster.People);
    }

    [Fact]
    public void An_entry_without_an_email_is_allowed()
    {
        Roster roster = Roster.FromJson("""[{ "name": "Meera" }]""");

        Assert.Null(roster.People[0].Email);
    }

    [Fact]
    public void Property_names_are_not_case_sensitive()
    {
        Roster roster = Roster.FromJson("""[{ "Name": "Meera", "EMAIL": "m@x.test" }]""");

        Assert.Equal("m@x.test", roster.People[0].Email);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{ "name": "Meera" }""")]
    [InlineData("""[{ "name": "  " }]""")]
    [InlineData("""[{ "name": "Meera" }, { "name": "meera" }]""")]
    [InlineData("null")]
    public void Unusable_roster_content_is_rejected_with_a_message(string json)
    {
        RosterException error = Assert.Throws<RosterException>(() => Roster.FromJson(json, "people.json"));

        Assert.StartsWith("people.json:", error.Message);
    }
}
