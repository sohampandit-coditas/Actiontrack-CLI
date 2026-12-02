using ActionTrack.Core.Items;
using ActionTrack.Core.People;

namespace ActionTrack.Core.Followup;

/// <summary>The outcome for one person. Exactly one of <see cref="DraftId"/> and <see cref="Error"/> is set.</summary>
public sealed record OwnerDraft(string PersonName, string Email, int ItemCount, string? DraftId, string? Error);

/// <summary>Why a person got no email: no address in the roster, or not in the roster at all.</summary>
public sealed record SkippedPerson(string PersonName, string Reason);

/// <summary>Everything a follow-up run did and left out (REQ-FUP-2, REQ-FUP-7).</summary>
public sealed record FollowupReport(
    IReadOnlyList<OwnerDraft> Drafts,
    IReadOnlyList<SkippedPerson> SkippedPeople,
    IReadOnlyList<ActionItem> AmbiguousOwnerItems,
    IReadOnlyList<ActionItem> UnknownOwnerItems,
    IReadOnlyList<ActionItem> NoOwnerItems)
{
    public bool AnyFailed => Drafts.Any(draft => draft.Error is not null);
}

/// <summary>Groups open and overdue items by owner and saves one draft per person (REQ-FUP-1, 2, 6).</summary>
public sealed class FollowupService(IDraftClient draftClient)
{
    /// <summary>
    /// Only people with a roster email get a draft. One failed draft is recorded and the rest continue.
    /// </summary>
    public async Task<FollowupReport> RunAsync(
        IReadOnlyList<ActionItem> items,
        Roster roster,
        DateOnly today,
        string? ownerFilter,
        CancellationToken cancellationToken)
    {
        List<ActionItem> candidates = ItemQuery.Apply(items, new ItemFilter(ownerFilter, null, null), today)
            .Where(item => StatusCalculator.For(item, today) != ItemStatus.Done)
            .ToList();

        List<OwnerDraft> drafts = new();
        List<SkippedPerson> skipped = new();

        IEnumerable<IGrouping<string, ActionItem>> byPerson = candidates
            .Where(item => item.OwnerKind == OwnerKind.Resolved)
            .GroupBy(item => item.PersonName!, StringComparer.Ordinal)
            .OrderBy(group => group.Key, StringComparer.Ordinal);

        foreach (IGrouping<string, ActionItem> group in byPerson)
        {
            Person? person = roster.People.FirstOrDefault(candidate => candidate.Name.Equals(group.Key, StringComparison.OrdinalIgnoreCase));
            if (person?.Email is null)
            {
                skipped.Add(new SkippedPerson(group.Key, person is null ? "not in the roster" : "no email address in the roster"));
                continue;
            }

            drafts.Add(await CreateDraftAsync(person, person.Email, group.ToList(), today, cancellationToken));
        }

        return new FollowupReport(
            drafts,
            skipped,
            candidates.Where(item => item.OwnerKind == OwnerKind.Ambiguous).ToList(),
            candidates.Where(item => item.OwnerKind == OwnerKind.Unknown).ToList(),
            candidates.Where(item => item.OwnerKind == OwnerKind.None).ToList());
    }

    private async Task<OwnerDraft> CreateDraftAsync(Person person, string email, List<ActionItem> items, DateOnly today, CancellationToken cancellationToken)
    {
        DraftRequest request = EmailComposer.Compose(person, email, items, today);
        try
        {
            DraftResult result = await draftClient.CreateDraftAsync(request, cancellationToken);
            return new OwnerDraft(person.Name, email, items.Count, result.DraftId, null);
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            // One person's failure must not stop the others (REQ-FUP-6); it is reported and the exit code is 1.
            return new OwnerDraft(person.Name, email, items.Count, null, error.Message);
        }
    }
}
