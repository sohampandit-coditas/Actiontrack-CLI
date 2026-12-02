using ActionTrack.Core.Notes;

namespace ActionTrack.Tests.Notes;

/// <summary>Covers REQ-ING-2 and AC-ING-2a..2f against the real sample files.</summary>
public sealed class NoteReaderAndMetadataTests
{
    private static NoteMetadataResult MetadataOf(string fileName)
    {
        NoteReadResult read = NoteReader.Read(TestPaths.Note(fileName));
        Assert.NotNull(read.Text);
        return NoteMetadataParser.Parse(read.Text);
    }

    [Fact]
    public void An_empty_file_is_skipped_AC_ING_2a()
    {
        NoteReadResult result = NoteReader.Read(TestPaths.Note("2026-09-09-notes-final-v2.md"));

        Assert.Null(result.Text);
        Assert.Contains("empty", result.SkipReason);
    }

    [Fact]
    public void A_binary_file_is_skipped_AC_ING_2b()
    {
        NoteReadResult result = NoteReader.Read(TestPaths.Note("scratch.md"));

        Assert.Null(result.Text);
        Assert.NotNull(result.SkipReason);
    }

    [Fact]
    public void A_note_with_no_date_is_malformed_AC_ING_2c()
    {
        NoteMetadataResult result = MetadataOf("untitled.md");

        Assert.Null(result.Metadata);
        Assert.Contains("no meeting date", result.Problem);
    }

    [Fact]
    public void A_date_that_is_not_a_date_is_malformed_and_the_reason_quotes_it_AC_ING_2d()
    {
        NoteMetadataResult result = MetadataOf("2026-10-03-sales-pipeline.md");

        Assert.Null(result.Metadata);
        Assert.Contains("sometime last week", result.Problem);
    }

    [Fact]
    public void A_note_without_attendees_is_valid_AC_ING_2e()
    {
        NoteMetadataResult result = MetadataOf("2026-09-23-standup.md");

        Assert.Equal(new DateOnly(2026, 9, 23), result.Metadata!.MeetingDate);
        Assert.Empty(result.Metadata.Attendees);
    }

    [Theory]
    [InlineData("2026-09-01-quote-portal-kickoff.md", "2026-09-01")]
    [InlineData("2026-09-09-qa-standup.md", "2026-09-09")]
    [InlineData("2026-09-14-onboarding-flow-design.md", "2026-09-14")]
    [InlineData("2026-09-16-standup.md", "2026-09-16")]
    public void Plain_long_form_and_front_matter_dates_all_parse_AC_ING_2f(string fileName, string expected)
    {
        Assert.Equal(DateOnly.Parse(expected), MetadataOf(fileName).Metadata!.MeetingDate);
    }

    [Fact]
    public void Attendees_are_read_from_a_header_line()
    {
        IReadOnlyList<string> attendees = MetadataOf("2026-09-02-standup.md").Metadata!.Attendees;

        Assert.Equal(["Rahul Mehta", "Sam Okafor", "Anita Desai"], attendees);
    }

    [Fact]
    public void Attendees_are_read_from_a_front_matter_list()
    {
        IReadOnlyList<string> attendees = MetadataOf("2026-09-16-standup.md").Metadata!.Attendees;

        Assert.Equal(["Anita Desai", "Lena Fischer", "Meera Iyer"], attendees);
    }

    [Fact]
    public void A_note_with_a_whitespace_only_body_is_skipped()
    {
        string path = Path.Combine(Path.GetTempPath(), $"actiontrack-{Guid.NewGuid():N}.md");
        File.WriteAllText(path, "  \n\n \t\n");
        try
        {
            Assert.Contains("only whitespace", NoteReader.Read(path).SkipReason);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Bytes_that_are_not_utf8_are_skipped()
    {
        string path = Path.Combine(Path.GetTempPath(), $"actiontrack-{Guid.NewGuid():N}.md");
        File.WriteAllBytes(path, [0x44, 0x61, 0x74, 0x65, 0x3A, 0xFF, 0xFE, 0x41]);
        try
        {
            Assert.Contains("UTF-8", NoteReader.Read(path).SkipReason);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
