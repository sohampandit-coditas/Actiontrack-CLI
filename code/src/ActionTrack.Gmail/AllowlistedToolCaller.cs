namespace ActionTrack.Gmail;

/// <summary>Makes one tool call on the mail server and returns its result as JSON text. Throws if the server reports an error.</summary>
public delegate Task<string> ToolCall(string toolName, IReadOnlyDictionary<string, object?> arguments, CancellationToken cancellationToken);

/// <summary>
/// The single route to the mail server. It checks <see cref="ToolAllowlist"/> before the call leaves the program,
/// so no caller can reach a tool such as send.
/// </summary>
public sealed class AllowlistedToolCaller(ToolCall callServer)
{
    public Task<string> CallAsync(string toolName, IReadOnlyDictionary<string, object?> arguments, CancellationToken cancellationToken)
    {
        ToolAllowlist.Require(toolName);
        return callServer(toolName, arguments, cancellationToken);
    }
}
