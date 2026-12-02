using ActionTrack.Core.Items;
using ActionTrack.Core.Notes;
using ActionTrack.Core.People;

namespace ActionTrack.Tests.Items;

/// <summary>Covers REQ-ING-5, AC-ING-5a, AC-ING-5b, and O2 (compound owners).</summary>
public sealed class ItemLineParserTests
{
    private static readonly DateOnly Tuesday = new(2026, 9, 8);

    private static readonly ItemLineParser Parser = new(new PersonResolver(Roster.LoadOrEmpty(TestPaths.RosterFile)));

    private static ParsedMention Parse(string text, bool completed = false, int lineNumber = 1) =>
        Parser.Parse(new CheckboxLine(lineNumber, completed, text), Tuesday);

    [Theory]
    [InlineData("Everyone to review the prototype before the next review")]
    [InlineData("TBD to write the design-system changelog")]
    [InlineData("Someone to update the CRM notes")]
    [InlineData("Team to decide on the launch date")]
    public void Placeholder_owner_words_mean_no_owner_AC_ING_5a(string text)
    {
        ParsedMention mention = Parse(text);

        Assert.Equal(OwnerKind.None, mention.Owner.Kind);
        Assert.False(mention.OwnerNotParsed);
    }

    [Fact]
    public void A_line_without_to_has_no_owner_keeps_its_whole_text_and_is_flagged_AC_ING_5b()
    {
        ParsedMention mention = Parse("@anita: audit colour contrast on the dashboard by Mon");

        Assert.Equal(OwnerKind.None, mention.Owner.Kind);
        Assert.True(mention.OwnerNotParsed);
        Assert.Equal("@anita: audit colour contrast on the dashboard", mention.Task);
        Assert.Equal(new DateOnly(2026, 9, 14), mention.DueDate);
    }

    [Fact]
    public void Owner_task_and_due_date_are_split_from_a_normal_line()
    {
        ParsedMention mention = Parse("Priya N. to send revised quote to Acme — by Friday", lineNumber: 7);

        Assert.Equal("Priya Nair", mention.Owner.Person!.Name);
        Assert.Equal("send revised quote to Acme", mention.Task);
        Assert.Equal("Friday", mention.DuePhrase);
        Assert.Equal(new DateOnly(2026, 9, 11), mention.DueDate);
        Assert.Equal(7, mention.LineNumber);
    }

    [Fact]
    public void The_split_happens_at_the_first_to_so_later_ones_stay_in_the_task()
    {
        ParsedMention mention = Parse("Meera to demo the portal to Acme on 2026-10-14");

        Assert.Equal("Meera", mention.Owner.OwnerText);
        Assert.Equal("demo the portal to Acme", mention.Task);
        Assert.Equal(new DateOnly(2026, 10, 14), mention.DueDate);
    }

    [Theory]
    [InlineData("Anita & Rahul to agree on the component API by Wednesday", "Anita & Rahul")]
    [InlineData("Lena (with Priya) to collect user feedback on the prototype by 2026-09-25", "Lena (with Priya)")]
    [InlineData("Karan and Sam to plan the cutover", "Karan and Sam")]
    public void Two_people_on_one_line_are_an_unknown_owner_kept_as_written(string text, string expectedOwnerText)
    {
        ParsedMention mention = Parse(text);

        Assert.Equal(OwnerKind.Unknown, mention.Owner.Kind);
        Assert.Equal(expectedOwnerText, mention.Owner.OwnerText);
    }

    [Fact]
    public void A_bare_name_shared_by_two_roster_people_stays_ambiguous()
    {
        ParsedMention mention = Parse("Priya to sign off the cutover checklist by Monday");

        Assert.Equal(OwnerKind.Ambiguous, mention.Owner.Kind);
    }

    [Fact]
    public void The_completed_flag_is_passed_through()
    {
        Assert.True(Parse("Rahul to set up the staging environment", completed: true).Completed);
    }

    [Fact]
    public void A_line_with_no_due_phrase_has_no_due_date_and_is_not_an_error()
    {
        ParsedMention mention = Parse("Sam to confirm cloud budget with finance");

        Assert.Null(mention.DueDate);
        Assert.Null(mention.DuePhrase);
        Assert.False(mention.ByPhraseNotUnderstood);
    }

    [Fact]
    public void An_unresolvable_by_phrase_is_flagged()
    {
        Assert.True(Parse("Sam to finish the draft by whenever it is ready").ByPhraseNotUnderstood);
    }
}
