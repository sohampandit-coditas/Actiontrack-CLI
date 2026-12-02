using ActionTrack.Core.Dates;

namespace ActionTrack.Tests.Dates;

/// <summary>Covers REQ-DATE and AC-DATE-1..6. Expected dates were worked out on a calendar, not from program output.</summary>
public sealed class DueDateResolverTests
{
    [Theory]
    // AC-DATE-1: meeting Tue 2026-09-01
    [InlineData("2026-09-01", "Friday", "2026-09-04")]
    [InlineData("2026-09-01", "Thursday", "2026-09-03")]
    [InlineData("2026-09-01", "Tuesday", "2026-09-01")]
    [InlineData("2026-09-01", "Monday", "2026-09-07")]
    [InlineData("2026-09-01", "tomorrow", "2026-09-02")]
    [InlineData("2026-09-01", "EOD", "2026-09-01")]
    [InlineData("2026-09-01", "end of day", "2026-09-01")]
    [InlineData("2026-09-01", "end of month", "2026-09-30")]
    [InlineData("2026-09-01", "mid-October", "2026-10-15")]
    [InlineData("2026-09-01", "next Tuesday", "2026-09-08")]
    // AC-DATE-2
    [InlineData("2026-09-03", "end of next week", "2026-09-11")]
    [InlineData("2026-09-14", "Wed 16 Sep", "2026-09-16")]
    // AC-DATE-3
    [InlineData("2026-09-21", "EOD tomorrow", "2026-09-22")]
    [InlineData("2026-10-05", "next Tuesday", "2026-10-13")]
    // AC-DATE-4
    [InlineData("2026-09-30", "2 Oct", "2026-10-02")]
    [InlineData("2026-09-10", "2026-09-14", "2026-09-14")]
    [InlineData("2026-09-30", "Oct 3rd", "2026-10-03")]
    [InlineData("2026-09-03", "10 Sep", "2026-09-10")]
    [InlineData("2026-09-29", "Saturday 10 Oct", "2026-10-10")]
    [InlineData("2026-09-09", "9 September 2026", "2026-09-09")]
    [InlineData("2026-09-08", "Wed", "2026-09-09")]
    [InlineData("2026-09-18", "Mon", "2026-09-21")]
    [InlineData("2026-09-30", "15 October", "2026-10-15")]
    public void Phrase_resolves_to_the_calendar_date(string meeting, string phrase, string expected)
    {
        DateOnly? resolved = DueDateResolver.Resolve(phrase, DateOnly.Parse(meeting));

        Assert.Equal(DateOnly.Parse(expected), resolved);
    }

    [Theory]
    [InlineData("soon")]
    [InlineData("31 Sep")]
    [InlineData("")]
    [InlineData("the vendor")]
    [InlineData("November")]
    public void Unrecognised_or_impossible_phrase_gives_no_date(string phrase)
    {
        Assert.Null(DueDateResolver.Resolve(phrase, new DateOnly(2026, 9, 1)));
    }
}
