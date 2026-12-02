namespace ActionTrack.Core.Followup;

/// <summary>Prints each email instead of saving it, so `--dry-run` contacts nobody (REQ-FUP-5).</summary>
public sealed class DryRunDraftClient(TextWriter output) : IDraftClient
{
    public const string DraftId = "dry-run";

    public Task<DraftResult> CreateDraftAsync(DraftRequest draft, CancellationToken cancellationToken)
    {
        output.WriteLine($"To: {draft.To}");
        output.WriteLine($"Subject: {draft.Subject}");
        output.WriteLine();
        output.WriteLine(draft.Body);
        output.WriteLine("----------------------------------------");
        return Task.FromResult(new DraftResult(DraftId));
    }
}
