namespace ActionTrack.Gmail;

/// <summary>Thrown before anything is sent to Gmail when code asks for a tool that is not allowed.</summary>
public sealed class ToolNotAllowedException(string toolName)
    : Exception($"Gmail tool \"{toolName}\" is not allowed: actiontrack only creates drafts and never sends");

/// <summary>The only Gmail tools this program may call (REQ-FUP-4). Everything else, including every send, is refused.</summary>
public static class ToolAllowlist
{
    public const string CreateDraft = "create_draft";

    private static readonly HashSet<string> Allowed = new([CreateDraft], StringComparer.Ordinal);

    public static IReadOnlyCollection<string> AllowedTools => Allowed;

    public static bool IsAllowed(string toolName) => Allowed.Contains(toolName);

    /// <summary>Throws <see cref="ToolNotAllowedException"/> unless the name is exactly an allowed tool.</summary>
    public static void Require(string toolName)
    {
        if (!IsAllowed(toolName))
        {
            throw new ToolNotAllowedException(toolName);
        }
    }
}
