using ActionTrack.Core.Followup;
using ActionTrack.Core.People;
using ActionTrack.Tests.Items;

namespace ActionTrack.Tests.Followup;

/// <summary>Covers REQ-FUP-3. Expected text is the example in 02-design.md section 7, written out by hand.</summary>
public sealed class EmailComposerTests
{
    private static readonly Person Karan = new("Karan Joshi", "karan@example.test");
    private static readonly DateOnly Today = new(2026, 11, 1);

    [Fact]
    public void The_email_matches_the_design_example_exactly()
    {
        DraftRequest draft = EmailComposer.Compose(Karan, "karan@example.test",
        [
            TestItems.Make("AT-1", task: "export last quarter invoices", due: "2026-09-10",
                file: "2026-09-03-billing-migration-sync.md", meetingDate: "2026-09-03"),
            TestItems.Make("AT-2", task: "send Acme the revised pricing sheet", due: "2026-12-10"),
            TestItems.Make("AT-3", task: "prepare the board finance slide"),
        ], Today);

        const string expectedBody =
            "Hi Karan,\n" +
            "\n" +
            "Overdue:\n" +
            "- Export last quarter invoices (due 2026-09-10, 52 days overdue, from billing migration sync 2026-09-03)\n" +
            "\n" +
            "Open:\n" +
            "- Send Acme the revised pricing sheet (due 2026-12-10)\n" +
            "- Prepare the board finance slide (no due date)\n" +
            "\n" +
            "Reply with anything that is done or blocked.";
        Assert.Equal("karan@example.test", draft.To);
        Assert.Equal("Action items: 1 overdue, 2 open", draft.Subject);
        Assert.Equal(expectedBody, draft.Body);
    }

    [Fact]
    public void Zero_counts_are_left_out_of_the_subject()
    {
        string onlyOverdue = EmailComposer.Compose(Karan, "k@x", [TestItems.Make("AT-1", due: "2026-09-10")], Today).Subject;
        string onlyOpen = EmailComposer.Compose(Karan, "k@x", [TestItems.Make("AT-1"), TestItems.Make("AT-2")], Today).Subject;

        Assert.Equal("Action items: 1 overdue", onlyOverdue);
        Assert.Equal("Action items: 2 open", onlyOpen);
    }

    [Fact]
    public void Done_items_are_left_out()
    {
        DraftRequest draft = EmailComposer.Compose(Karan, "k@x",
            [TestItems.Make("AT-1", task: "still to do"), TestItems.Make("AT-2", task: "already finished", noteDone: true)], Today);

        Assert.Contains("Still to do", draft.Body);
        Assert.DoesNotContain("already finished", draft.Body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Each_group_lists_the_oldest_due_date_first_and_undated_items_last()
    {
        DraftRequest draft = EmailComposer.Compose(Karan, "k@x",
        [
            TestItems.Make("AT-1", task: "later overdue", due: "2026-10-20"),
            TestItems.Make("AT-2", task: "earlier overdue", due: "2026-09-02"),
            TestItems.Make("AT-3", task: "no date"),
            TestItems.Make("AT-4", task: "soon", due: "2026-11-05"),
        ], Today);

        string[] lines = draft.Body.Split('\n').Where(line => line.StartsWith("- ", StringComparison.Ordinal)).ToArray();

        Assert.Equal(4, lines.Length);
        Assert.StartsWith("- Earlier overdue", lines[0]);
        Assert.StartsWith("- Later overdue", lines[1]);
        Assert.StartsWith("- Soon", lines[2]);
        Assert.StartsWith("- No date", lines[3]);
    }

    [Fact]
    public void The_greeting_uses_the_first_word_of_the_name_or_the_whole_one_word_name()
    {
        Assert.StartsWith("Hi Meera,", EmailComposer.Compose(new Person("Meera", "m@x"), "m@x", [TestItems.Make("AT-1")], Today).Body);
        Assert.StartsWith("Hi Lena,", EmailComposer.Compose(new Person("Lena Fischer", "l@x"), "l@x", [TestItems.Make("AT-1")], Today).Body);
    }

    [Fact]
    public void The_email_uses_plain_newlines_on_every_operating_system()
    {
        DraftRequest draft = EmailComposer.Compose(Karan, "k@x", [TestItems.Make("AT-1")], Today);

        Assert.DoesNotContain('\r', draft.Body);
    }
}
