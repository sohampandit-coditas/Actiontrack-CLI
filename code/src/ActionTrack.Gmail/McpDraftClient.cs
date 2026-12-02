using System.Text.Json;
using ActionTrack.Core.Followup;

namespace ActionTrack.Gmail;

/// <summary>Saves emails as Gmail drafts through the Gmail MCP server. Uses only the allowlisted `create_draft` tool (REQ-FUP-4).</summary>
public sealed class McpDraftClient(AllowlistedToolCaller toolCaller) : IDraftClient
{
    public async Task<DraftResult> CreateDraftAsync(DraftRequest draft, CancellationToken cancellationToken)
    {
        // Plain text body, one recipient, no reply-to: the draft is a new message for the owner to review.
        Dictionary<string, object?> arguments = new()
        {
            ["to"] = new[] { draft.To },
            ["subject"] = draft.Subject,
            ["body"] = draft.Body,
        };

        string resultJson = await toolCaller.CallAsync(ToolAllowlist.CreateDraft, arguments, cancellationToken);
        return new DraftResult(ReadDraftId(resultJson));
    }

    private static string ReadDraftId(string resultJson)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(resultJson);
            if (document.RootElement.TryGetProperty("id", out JsonElement id) && id.ValueKind == JsonValueKind.String && id.GetString() is { Length: > 0 } draftId)
            {
                return draftId;
            }
        }
        catch (JsonException)
        {
            // Falls through to the error below, which names what came back.
        }

        throw new InvalidOperationException($"Gmail did not return a draft id (got: {Shorten(resultJson)})");
    }

    private static string Shorten(string text) => text.Length <= 200 ? text : text[..200] + "...";
}
