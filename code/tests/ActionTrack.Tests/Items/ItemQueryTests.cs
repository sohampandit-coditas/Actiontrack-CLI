using ActionTrack.Core.Items;
using ActionTrack.Core.People;

namespace ActionTrack.Tests.Items;

/// <summary>Covers REQ-LST-1 (order) and REQ-LST-3 (filters), AC-LST-3, AC-LST-4.</summary>
public sealed class ItemQueryTests
{
    private static readonly DateOnly Today = new(2026, 12, 2);
    private static readonly ItemFilter NoFilter = new(null, null, null);

    private static readonly ActionItem[] Items =
    [
        TestItems.Make("AT-1", "Karan Joshi", "export invoices", due: "2026-09-10"),
        TestItems.Make("AT-2", "Karan Joshi", "freeze edits", due: "2026-10-09"),
        TestItems.Make("AT-3", "Karan Joshi", "approve spend", due: "2026-09-05", noteDone: true),
        TestItems.Make("AT-4", "Priya Nair", "write plan", due: "2026-09-25"),
        TestItems.Make("AT-5", "Priya Shah", "run tests", due: "2027-01-15"),
        TestItems.Make("AT-6", null, "update wiki", kind: OwnerKind.Ambiguous, ownerText: "Priya"),
        TestItems.Make("AT-7", "Meera Iyer", "book call"),
    ];

    [Fact]
    public void No_filter_returns_everything_sorted_by_due_date_with_undated_items_last_REQ_LST_1()
    {
        IReadOnlyList<ActionItem> result = ItemQuery.Apply(Items, NoFilter, Today);

        Assert.Equal(["AT-3", "AT-1", "AT-4", "AT-2", "AT-5", "AT-6", "AT-7"], result.Select(item => item.Id));
    }

    [Fact]
    public void Owner_filter_matches_full_name_or_first_name_ignoring_case()
    {
        Assert.Equal(["AT-3", "AT-1", "AT-2"], ItemQuery.Apply(Items, NoFilter with { Owner = "karan" }, Today).Select(item => item.Id));
        Assert.Equal(["AT-4"], ItemQuery.Apply(Items, NoFilter with { Owner = "Priya Nair" }, Today).Select(item => item.Id));
    }

    [Fact]
    public void A_bare_first_name_finds_both_people_and_the_ambiguous_items()
    {
        IReadOnlyList<ActionItem> result = ItemQuery.Apply(Items, NoFilter with { Owner = "Priya" }, Today);

        Assert.Equal(["AT-4", "AT-5", "AT-6"], result.Select(item => item.Id));
    }

    [Theory]
    [InlineData(ItemStatus.Done, new[] { "AT-3" })]
    [InlineData(ItemStatus.Overdue, new[] { "AT-1", "AT-4", "AT-2" })]
    [InlineData(ItemStatus.Open, new[] { "AT-5", "AT-6", "AT-7" })]
    public void Status_filter_uses_the_date_given_and_the_three_statuses_do_not_overlap(ItemStatus status, string[] expectedIds)
    {
        IReadOnlyList<ActionItem> result = ItemQuery.Apply(Items, NoFilter with { Status = status }, Today);

        Assert.Equal(expectedIds, result.Select(item => item.Id));
    }

    [Fact]
    public void Due_before_is_strict_and_leaves_out_items_with_no_due_date()
    {
        IReadOnlyList<ActionItem> result = ItemQuery.Apply(Items, NoFilter with { DueBefore = new DateOnly(2026, 9, 25) }, Today);

        Assert.Equal(["AT-3", "AT-1"], result.Select(item => item.Id));
    }

    [Fact]
    public void All_three_filters_combine_with_and_AC_LST_4()
    {
        ItemFilter filter = new("Karan", ItemStatus.Overdue, new DateOnly(2026, 10, 1));

        IReadOnlyList<ActionItem> result = ItemQuery.Apply(Items, filter, Today);

        Assert.Equal(["AT-1"], result.Select(item => item.Id));
    }

    [Fact]
    public void Items_with_no_owner_or_no_due_date_are_still_listed_AC_LST_3()
    {
        IReadOnlyList<ActionItem> result = ItemQuery.Apply(
            [TestItems.Make("AT-9", null, "decide launch date")], NoFilter, Today);

        Assert.Single(result);
    }

    [Fact]
    public void Items_due_on_the_same_day_are_ordered_by_id()
    {
        ActionItem[] sameDay = [TestItems.Make("AT-b", due: "2026-09-10"), TestItems.Make("AT-a", due: "2026-09-10")];

        Assert.Equal(["AT-a", "AT-b"], ItemQuery.Apply(sameDay, NoFilter, Today).Select(item => item.Id));
    }
}
