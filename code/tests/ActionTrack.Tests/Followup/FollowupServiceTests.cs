using ActionTrack.Core.Followup;
using ActionTrack.Core.Items;
using ActionTrack.Core.People;
using ActionTrack.Tests.Items;

namespace ActionTrack.Tests.Followup;

/// <summary>Covers REQ-FUP-1, REQ-FUP-2, REQ-FUP-6, REQ-FUP-7 and AC-FUP-2a with a recording stand-in for Gmail.</summary>
public sealed class FollowupServiceTests
{
    private static readonly DateOnly Today = new(2026, 11, 1);

    private static readonly Roster Roster = Roster.FromJson("""
        [
          { "name": "Karan Joshi", "email": "karan@example.test" },
          { "name": "Meera Iyer", "email": "meera@example.test" },
          { "name": "Sam Okafor" },
          { "name": "Priya Nair", "email": "priya.nair@example.test" },
          { "name": "Priya Shah", "email": "priya.shah@example.test" }
        ]
        """);

    private static Task<FollowupReport> Run(RecordingDraftClient client, IReadOnlyList<ActionItem> items, string? owner = null) =>
        new FollowupService(client).RunAsync(items, Roster, Today, owner, CancellationToken.None);

    [Fact]
    public async Task One_draft_per_person_with_open_or_overdue_items_and_none_for_done_only_people_REQ_FUP_1()
    {
        RecordingDraftClient client = new();

        FollowupReport report = await Run(client,
        [
            TestItems.Make("AT-1", "Karan Joshi", due: "2026-10-01"),
            TestItems.Make("AT-2", "Karan Joshi"),
            TestItems.Make("AT-3", "Meera Iyer", noteDone: true),
        ]);

        DraftRequest draft = Assert.Single(client.Drafts);
        Assert.Equal("karan@example.test", draft.To);
        Assert.Equal(2, Assert.Single(report.Drafts).ItemCount);
    }

    [Fact]
    public async Task Items_of_an_ambiguous_Priya_get_no_email_and_are_reported_AC_FUP_2a()
    {
        RecordingDraftClient client = new();

        FollowupReport report = await Run(client,
        [
            TestItems.Make("AT-1", null, "sign off the checklist", kind: OwnerKind.Ambiguous, ownerText: "Priya"),
            TestItems.Make("AT-2", "Priya Nair", "write the plan"),
        ]);

        Assert.Equal(["priya.nair@example.test"], client.Drafts.Select(draft => draft.To));
        Assert.DoesNotContain("checklist", client.Drafts[0].Body, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("AT-1", Assert.Single(report.AmbiguousOwnerItems).Id);
    }

    [Fact]
    public async Task Unknown_and_no_owner_items_are_reported_not_emailed_REQ_FUP_2()
    {
        RecordingDraftClient client = new();

        FollowupReport report = await Run(client,
        [
            TestItems.Make("AT-1", null, kind: OwnerKind.Unknown, ownerText: "Anita & Rahul"),
            TestItems.Make("AT-2", null, kind: OwnerKind.None, ownerText: "Everyone"),
        ]);

        Assert.Empty(client.Drafts);
        Assert.Single(report.UnknownOwnerItems);
        Assert.Single(report.NoOwnerItems);
    }

    [Fact]
    public async Task A_person_with_no_email_or_not_in_the_roster_is_skipped_with_the_reason_REQ_FUP_2()
    {
        RecordingDraftClient client = new();

        FollowupReport report = await Run(client,
        [
            TestItems.Make("AT-1", "Sam Okafor"),
            TestItems.Make("AT-2", "Lena Fischer"),
        ]);

        Assert.Empty(client.Drafts);
        Assert.Contains(report.SkippedPeople, person => person.PersonName == "Sam Okafor" && person.Reason.Contains("no email", StringComparison.Ordinal));
        Assert.Contains(report.SkippedPeople, person => person.PersonName == "Lena Fischer" && person.Reason.Contains("not in the roster", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_owner_filter_limits_the_run_to_one_person()
    {
        RecordingDraftClient client = new();

        await Run(client, [TestItems.Make("AT-1", "Karan Joshi"), TestItems.Make("AT-2", "Meera Iyer")], owner: "meera");

        Assert.Equal(["meera@example.test"], client.Drafts.Select(draft => draft.To));
    }

    [Fact]
    public async Task One_failed_draft_is_reported_and_the_others_still_go_through_REQ_FUP_6()
    {
        RecordingDraftClient client = new(failForRecipient: "karan@example.test");

        FollowupReport report = await Run(client, [TestItems.Make("AT-1", "Karan Joshi"), TestItems.Make("AT-2", "Meera Iyer")]);

        Assert.True(report.AnyFailed);
        Assert.Equal(["meera@example.test"], client.Drafts.Select(draft => draft.To));
        Assert.Contains("simulated Gmail failure", report.Drafts.Single(draft => draft.PersonName == "Karan Joshi").Error);
        Assert.Equal("draft-1", report.Drafts.Single(draft => draft.PersonName == "Meera Iyer").DraftId);
    }

    [Fact]
    public async Task Cancelling_stops_the_run_instead_of_being_reported_as_a_failed_draft()
    {
        using CancellationTokenSource source = new();
        CancellingClient client = new(source);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new FollowupService(client).RunAsync([TestItems.Make("AT-1", "Karan Joshi")], Roster, Today, null, source.Token));
    }

    private sealed class CancellingClient(CancellationTokenSource source) : IDraftClient
    {
        public Task<DraftResult> CreateDraftAsync(DraftRequest draft, CancellationToken cancellationToken)
        {
            source.Cancel();
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(new DraftResult("never"));
        }
    }
}
