namespace ActionTrack.Core.Followup;

/// <summary>An email to be saved as a draft.</summary>
public sealed record DraftRequest(string To, string Subject, string Body);

/// <summary>What the mail system called the draft it created.</summary>
public sealed record DraftResult(string DraftId);

/// <summary>
/// Saves an email as a draft. It has no send method on purpose: nothing that holds this interface can send mail (REQ-FUP-4).
/// </summary>
public interface IDraftClient
{
    Task<DraftResult> CreateDraftAsync(DraftRequest draft, CancellationToken cancellationToken);
}
