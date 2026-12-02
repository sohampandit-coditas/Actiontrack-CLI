using ActionTrack.Core.Items;

namespace ActionTrack.Tests.Items;

/// <summary>Covers REQ-LST-2 and AC-LST-1: status is computed from the date, never stored.</summary>
public sealed class StatusCalculatorTests
{
    private static readonly DateOnly Today = new(2026, 9, 20);

    [Fact]
    public void Due_before_today_and_not_done_is_overdue_AC_LST_1()
    {
        Assert.Equal(ItemStatus.Overdue, StatusCalculator.For(TestItems.Make("a", due: "2026-09-18"), Today));
    }

    [Fact]
    public void Due_today_is_still_open_AC_LST_1()
    {
        Assert.Equal(ItemStatus.Open, StatusCalculator.For(TestItems.Make("a", due: "2026-09-20"), Today));
    }

    [Fact]
    public void Due_later_is_open()
    {
        Assert.Equal(ItemStatus.Open, StatusCalculator.For(TestItems.Make("a", due: "2026-09-21"), Today));
    }

    [Fact]
    public void No_due_date_is_open_and_never_overdue()
    {
        Assert.Equal(ItemStatus.Open, StatusCalculator.For(TestItems.Make("a"), new DateOnly(2030, 1, 1)));
    }

    [Fact]
    public void Done_wins_over_a_past_due_date_whether_ticked_in_notes_or_marked_by_command()
    {
        ActionItem ticked = TestItems.Make("a", due: "2026-09-01", noteDone: true);
        ActionItem marked = TestItems.Make("b", due: "2026-09-01", cliDoneAt: DateTimeOffset.UtcNow);

        Assert.Equal(ItemStatus.Done, StatusCalculator.For(ticked, Today));
        Assert.Equal(ItemStatus.Done, StatusCalculator.For(marked, Today));
    }

    [Fact]
    public void The_same_item_changes_status_as_today_moves_AC_LST_2()
    {
        ActionItem item = TestItems.Make("a", due: "2026-10-01");

        Assert.Equal(ItemStatus.Open, StatusCalculator.For(item, new DateOnly(2026, 10, 1)));
        Assert.Equal(ItemStatus.Overdue, StatusCalculator.For(item, new DateOnly(2026, 10, 2)));
    }
}
