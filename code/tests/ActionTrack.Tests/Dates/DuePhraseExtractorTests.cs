using ActionTrack.Core.Dates;

namespace ActionTrack.Tests.Dates;

/// <summary>Covers phrase extraction from real sample lines (REQ-DATE, AC-DATE-5, AC-DATE-6).</summary>
public sealed class DuePhraseExtractorTests
{
    private static readonly DateOnly Meeting = new(2026, 9, 8);

    [Theory]
    [InlineData("send revised quote to Acme — by Friday", "send revised quote to Acme", "Friday", "2026-09-11")]
    [InlineData("send the revised quote to Acme by Friday", "send the revised quote to Acme", "Friday", "2026-09-11")]
    [InlineData("write acceptance tests for the signup flow by 18 Sep", "write acceptance tests for the signup flow", "18 Sep", "2026-09-18")]
    [InlineData("demo the portal to Acme on 2026-10-14", "demo the portal to Acme", "2026-10-14", "2026-10-14")]
    [InlineData("freeze invoice edits from 9 Oct", "freeze invoice edits", "9 Oct", "2026-10-09")]
    [InlineData("schedule cutover for Saturday 10 Oct", "schedule cutover", "Saturday 10 Oct", "2026-10-10")]
    [InlineData("pull Acme's usage report for the last 6 months by tomorrow", "pull Acme's usage report for the last 6 months", "tomorrow", "2026-09-09")]
    public void Due_phrase_is_removed_from_the_task_and_resolved(string text, string task, string phrase, string expected)
    {
        DueExtraction result = DuePhraseExtractor.Extract(text, Meeting);

        Assert.Equal(task, result.TaskText);
        Assert.Equal(phrase, result.DuePhrase);
        Assert.Equal(DateOnly.Parse(expected), result.DueDate);
        Assert.False(result.ByPhraseNotUnderstood);
    }

    [Fact]
    public void Task_without_a_due_phrase_is_returned_whole_with_no_date()
    {
        DueExtraction result = DuePhraseExtractor.Extract("confirm cloud budget with finance", Meeting);

        Assert.Equal("confirm cloud budget with finance", result.TaskText);
        Assert.Null(result.DueDate);
        Assert.Null(result.DuePhrase);
        Assert.False(result.ByPhraseNotUnderstood);
    }

    [Fact]
    public void Unresolvable_for_phrase_stays_in_the_task_without_a_report()
    {
        DueExtraction result = DuePhraseExtractor.Extract("review the welcome email for accessibility", Meeting);

        Assert.Equal("review the welcome email for accessibility", result.TaskText);
        Assert.Null(result.DueDate);
        Assert.False(result.ByPhraseNotUnderstood);
    }

    [Fact]
    public void Unresolvable_by_phrase_is_flagged_and_the_task_is_kept_whole()
    {
        DueExtraction result = DuePhraseExtractor.Extract("finish the draft by whenever it is ready", Meeting);

        Assert.Equal("finish the draft by whenever it is ready", result.TaskText);
        Assert.Null(result.DueDate);
        Assert.True(result.ByPhraseNotUnderstood);
    }
}
