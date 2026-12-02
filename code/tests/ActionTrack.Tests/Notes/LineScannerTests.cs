using ActionTrack.Core.Notes;

namespace ActionTrack.Tests.Notes;

/// <summary>Covers REQ-ING-4 and AC-ING-4a..4d. Expected counts were read off the sample notes by hand.</summary>
public sealed class LineScannerTests
{
    private static ScanResult ScanFile(string fileName) => LineScanner.Scan(File.ReadAllText(TestPaths.Note(fileName)));

    [Fact]
    public void A_quoted_checkbox_is_not_an_item_AC_ING_4a()
    {
        ScanResult result = ScanFile("2026-09-21-incident-review.md");

        Assert.Equal(4, result.Checkboxes.Count);
        Assert.DoesNotContain(result.Checkboxes, line => line.Text.EndsWith("by Friday", StringComparison.Ordinal) && line.Text.StartsWith("Karan", StringComparison.Ordinal));
        Assert.Contains(result.Checkboxes, line => line.Text == "Karan to refund affected customers");
    }

    [Fact]
    public void Lines_in_a_code_fence_or_an_html_comment_are_ignored_AC_ING_4b()
    {
        ScanResult result = ScanFile("2026-10-09-security-review.md");

        Assert.Equal(4, result.Checkboxes.Count);
        Assert.DoesNotContain(result.Checkboxes, line => line.Text.Contains("Owner to remediate", StringComparison.Ordinal));
        Assert.DoesNotContain(result.Checkboxes, line => line.Text.Contains("hardware tokens", StringComparison.Ordinal));
        Assert.Single(result.Checkboxes, line => line.Completed);
    }

    [Fact]
    public void A_nested_checkbox_is_an_item_AC_ING_4c()
    {
        ScanResult result = ScanFile("2026-09-30-q4-offsite.md");

        Assert.Equal(5, result.Checkboxes.Count);
        Assert.Contains(result.Checkboxes, line => line.Text.StartsWith("Karan to validate targets", StringComparison.Ordinal));
    }

    [Fact]
    public void Other_bullets_tables_and_action_lines_are_reported_not_parsed_AC_ING_4d()
    {
        ScanResult result = ScanFile("2026-09-30-q4-offsite.md");

        Assert.Equal(
            [UnparsedKind.AsteriskOrPlusBullet, UnparsedKind.AsteriskOrPlusBullet, UnparsedKind.TableRow, UnparsedKind.ActionPrefix],
            result.Unparsed.Select(line => line.Kind));
        Assert.All(result.Unparsed, line => Assert.True(line.LineNumber > 0));
    }

    [Fact]
    public void The_table_header_row_is_not_reported()
    {
        ScanResult result = ScanFile("2026-09-30-q4-offsite.md");

        Assert.DoesNotContain(result.Unparsed, line => line.Text.Contains("Owner | Action", StringComparison.Ordinal));
    }

    [Fact]
    public void Capital_X_counts_as_completed_and_asterisk_and_plus_lines_are_reported()
    {
        ScanResult result = ScanFile("2026-10-02-finance-sync.md");

        Assert.Equal(2, result.Checkboxes.Count);
        Assert.Single(result.Checkboxes, line => line.Completed);
        Assert.Equal(2, result.Unparsed.Count);
    }

    [Fact]
    public void An_unclosed_fence_hides_everything_after_it()
    {
        ScanResult result = LineScanner.Scan("- [ ] A to one\n```\n- [ ] B to two\n- [ ] C to three\n");

        Assert.Equal(["A to one"], result.Checkboxes.Select(line => line.Text));
    }

    [Fact]
    public void A_comment_spread_over_several_lines_hides_its_content()
    {
        ScanResult result = LineScanner.Scan("<!--\n- [ ] A to hide\n-->\n- [ ] B to keep\n");

        Assert.Equal(["B to keep"], result.Checkboxes.Select(line => line.Text));
    }

    [Fact]
    public void Line_numbers_count_from_one()
    {
        ScanResult result = LineScanner.Scan("intro\n- [ ] A to one\n");

        Assert.Equal(2, result.Checkboxes[0].LineNumber);
    }
}
