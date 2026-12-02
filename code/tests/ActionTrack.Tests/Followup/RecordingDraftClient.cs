using ActionTrack.Core.Followup;

namespace ActionTrack.Tests.Followup;

/// <summary>A stand-in mail connection that records every draft it is asked to create. Can be told to fail for one recipient.</summary>
internal sealed class RecordingDraftClient(string? failForRecipient = null) : IDraftClient
{
    public List<DraftRequest> Drafts { get; } = new();

    public Task<DraftResult> CreateDraftAsync(DraftRequest draft, CancellationToken cancellationToken)
    {
        if (draft.To == failForRecipient)
        {
            throw new InvalidOperationException("simulated Gmail failure");
        }

        Drafts.Add(draft);
        return Task.FromResult(new DraftResult($"draft-{Drafts.Count}"));
    }
}
