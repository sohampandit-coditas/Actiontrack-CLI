using ActionTrack.Core.Items;

namespace ActionTrack.Tests.Items;

/// <summary>Covers REQ-DON-1..3 at the logic level.</summary>
public sealed class ItemCompletionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 2, 9, 0, 0, TimeSpan.Zero);

    private static readonly ActionItem[] Items =
    [
        TestItems.Make("AT-aaaaaa", task: "open one"),
        TestItems.Make("AT-bbbbbb", task: "ticked in notes", noteDone: true),
    ];

    [Fact]
    public void An_open_item_is_marked_done_with_the_time_REQ_DON_1()
    {
        MarkDoneResult result = ItemCompletion.MarkDone(Items, "AT-aaaaaa", Now);

        Assert.Equal(MarkDoneOutcome.Marked, result.Outcome);
        Assert.Equal(Now, result.Items.Single(item => item.Id == "AT-aaaaaa").CliDoneAt);
        Assert.True(result.Items.Single(item => item.Id == "AT-aaaaaa").IsDone);
    }

    [Fact]
    public void Other_items_are_not_touched()
    {
        MarkDoneResult result = ItemCompletion.MarkDone(Items, "AT-aaaaaa", Now);

        Assert.Same(Items[1], result.Items.Single(item => item.Id == "AT-bbbbbb"));
    }

    [Fact]
    public void An_unknown_id_changes_nothing_REQ_DON_2()
    {
        MarkDoneResult result = ItemCompletion.MarkDone(Items, "AT-zzzzzz", Now);

        Assert.Equal(MarkDoneOutcome.NotFound, result.Outcome);
        Assert.Same(Items, result.Items);
    }

    [Theory]
    [InlineData("AT-bbbbbb")]
    public void An_item_that_is_already_done_changes_nothing_REQ_DON_2(string id)
    {
        MarkDoneResult result = ItemCompletion.MarkDone(Items, id, Now);

        Assert.Equal(MarkDoneOutcome.AlreadyDone, result.Outcome);
        Assert.Null(result.Items.Single(item => item.Id == id).CliDoneAt);
    }

    [Theory]
    [InlineData("at-aaaaaa")]
    [InlineData("AT-AAAAAA")]
    [InlineData("  AT-aaaaaa  ")]
    public void The_id_is_matched_ignoring_case_and_surrounding_spaces_REQ_DON_3(string id)
    {
        Assert.Equal(MarkDoneOutcome.Marked, ItemCompletion.MarkDone(Items, id, Now).Outcome);
    }
}
