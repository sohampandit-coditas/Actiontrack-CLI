using ActionTrack.Core.Items;
using ActionTrack.Core.Notes;
using ActionTrack.Core.People;

namespace ActionTrack.Tests.Items;

/// <summary>Covers REQ-DUP-1, REQ-DUP-2, REQ-ING-6 (AC-DUP-1a..1c, 2a, AC-ING-6a..6d). Lines are copied from the sample notes.</summary>
public sealed class ItemMergerTests
{
    private static readonly ItemLineParser Parser = new(new PersonResolver(Roster.LoadOrEmpty(TestPaths.RosterFile)));

    private static SourcedMention Line(string file, string date, string text, bool completed = false)
    {
        DateOnly meetingDate = DateOnly.Parse(date);
        ParsedMention parsed = Parser.Parse(new CheckboxLine(1, completed, text), meetingDate);
        return new SourcedMention(file, meetingDate, parsed);
    }

    [Fact]
    public void The_same_line_in_two_meetings_is_one_item_with_two_sources_AC_DUP_1b()
    {
        IReadOnlyList<ActionItem> items = ItemMerger.Merge(
        [
            Line("2026-09-15-quote-portal-weekly.md", "2026-09-15", "Anita to share updated wireframes by Thursday"),
            Line("2026-09-22-quote-portal-weekly.md", "2026-09-22", "Anita to share updated wireframes by Thursday"),
        ]);

        ActionItem item = Assert.Single(items);
        Assert.Equal(2, item.Mentions.Count);
        Assert.Equal(new DateOnly(2026, 9, 24), item.DueDate);
    }

    [Fact]
    public void A_later_mention_with_a_date_gives_the_item_its_due_date_AC_DUP_1c_and_2a()
    {
        IReadOnlyList<ActionItem> items = ItemMerger.Merge(
        [
            Line("2026-09-01-quote-portal-kickoff.md", "2026-09-01", "Sam to confirm cloud budget with finance"),
            Line("2026-09-15-quote-portal-weekly.md", "2026-09-15", "Sam to confirm cloud budget with finance by Friday"),
        ]);

        ActionItem item = Assert.Single(items);
        Assert.Equal(new DateOnly(2026, 9, 18), item.DueDate);
        Assert.Equal("Friday", item.DuePhrase);
    }

    [Fact]
    public void A_later_mention_without_a_date_does_not_clear_an_earlier_date()
    {
        IReadOnlyList<ActionItem> items = ItemMerger.Merge(
        [
            Line("a.md", "2026-09-10", "Karan to send the pricing sheet by 2026-09-14"),
            Line("b.md", "2026-09-20", "Karan to send the pricing sheet"),
        ]);

        Assert.Equal(new DateOnly(2026, 9, 14), Assert.Single(items).DueDate);
    }

    [Fact]
    public void A_resolved_Priya_and_a_bare_Priya_stay_separate_items_AC_DUP_1a()
    {
        IReadOnlyList<ActionItem> items = ItemMerger.Merge(
        [
            Line("2026-09-08-quote-portal-weekly.md", "2026-09-08", "Priya N. to send revised quote to Acme — by Friday"),
            Line("2026-09-15-quote-portal-weekly.md", "2026-09-15", "Priya to send the revised quote to Acme", completed: true),
        ]);

        Assert.Equal(2, items.Count);
        Assert.Single(items, item => item.OwnerKind == OwnerKind.Resolved && !item.IsDone);
        Assert.Single(items, item => item.OwnerKind == OwnerKind.Ambiguous && item.IsDone);
    }

    [Fact]
    public void An_open_line_ticked_in_a_later_meeting_is_one_done_item_AC_ING_6a()
    {
        IReadOnlyList<ActionItem> items = ItemMerger.Merge(
        [
            Line("2026-09-01-quote-portal-kickoff.md", "2026-09-01", "Rahul to set up the staging environment by 2026-09-08"),
            Line("2026-09-08-quote-portal-weekly.md", "2026-09-08", "Rahul to set up the staging environment", completed: true),
        ]);

        ActionItem item = Assert.Single(items);
        Assert.True(item.IsDone);
        Assert.Equal(2, item.Mentions.Count);
    }

    [Fact]
    public void A_ticked_line_with_no_open_partner_becomes_a_done_item_AC_ING_6b()
    {
        IReadOnlyList<ActionItem> items = ItemMerger.Merge(
            [Line("2026-10-10-sales-weekly.md", "2026-10-10", "Lena to update the Acme account notes", completed: true)]);

        ActionItem item = Assert.Single(items);
        Assert.True(item.IsDone);
        Assert.Equal("Lena Fischer", item.PersonName);
    }

    [Fact]
    public void An_open_line_after_a_ticked_one_reopens_the_item_AC_ING_6c()
    {
        IReadOnlyList<ActionItem> items = ItemMerger.Merge(
        [
            Line("a.md", "2026-09-01", "Sam to rotate the staging credentials", completed: true),
            Line("b.md", "2026-09-10", "Sam to rotate the staging credentials"),
        ]);

        Assert.False(Assert.Single(items).IsDone);
    }

    [Fact]
    public void A_capital_X_tick_on_the_second_meeting_completes_the_item_AC_ING_6d()
    {
        IReadOnlyList<ActionItem> items = ItemMerger.Merge(
        [
            Line("2026-09-30-standup.md", "2026-09-30", "Karan to approve the Q4 cloud spend by 2026-10-02"),
            Line("2026-10-02-finance-sync.md", "2026-10-02", "Karan to approve the Q4 cloud spend", completed: true),
        ]);

        ActionItem item = Assert.Single(items);
        Assert.True(item.IsDone);
        Assert.Equal(new DateOnly(2026, 10, 2), item.DueDate);
    }

    [Fact]
    public void The_result_does_not_depend_on_the_order_mentions_arrive_in()
    {
        SourcedMention[] mentions =
        [
            Line("a.md", "2026-09-01", "Sam to confirm cloud budget with finance"),
            Line("b.md", "2026-09-15", "Sam to confirm cloud budget with finance by Friday"),
            Line("c.md", "2026-09-22", "Sam to confirm cloud budget with finance", completed: true),
            Line("d.md", "2026-09-22", "Anita to share wireframes"),
        ];

        IReadOnlyList<ActionItem> forward = ItemMerger.Merge(mentions);
        IReadOnlyList<ActionItem> backward = ItemMerger.Merge(mentions.Reverse());

        Assert.Equal(forward.Select(item => (item.Id, item.DueDate, item.IsDone, item.Mentions.Count)),
                     backward.Select(item => (item.Id, item.DueDate, item.IsDone, item.Mentions.Count)));
    }

    [Fact]
    public void Items_come_back_sorted_by_id()
    {
        IReadOnlyList<ActionItem> items = ItemMerger.Merge(
        [
            Line("a.md", "2026-09-01", "Sam to one"),
            Line("a.md", "2026-09-01", "Anita to two"),
            Line("a.md", "2026-09-01", "Karan to three"),
        ]);

        Assert.Equal(items.Select(item => item.Id).Order(StringComparer.Ordinal), items.Select(item => item.Id));
    }
}
