using ActionTrack.Core.Followup;
using ModelContextProtocol.Authentication;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace ActionTrack.Gmail;

/// <summary>
/// The real Gmail connection. Connects and signs in on the first draft, then reuses the connection.
/// Asks Google only for the draft-creating scope, so even a bug here could not send mail.
/// </summary>
public sealed class GmailDraftClient : IDraftClient, IAsyncDisposable
{
    public const string ClientIdVariable = "ACTIONTRACK_GOOGLE_CLIENT_ID";
    public const string ClientSecretVariable = "ACTIONTRACK_GOOGLE_CLIENT_SECRET";

    private const string Endpoint = "https://gmailmcp.googleapis.com/mcp/v1";
    private const string DraftsCreateScope = "https://www.googleapis.com/auth/gmail.drafts.create";

    private readonly string clientId;
    private readonly string clientSecret;
    private readonly TextWriter progress;
    private McpClient? client;
    private Task<McpDraftClient>? connection;

    private GmailDraftClient(string clientId, string clientSecret, TextWriter progress)
    {
        this.clientId = clientId;
        this.clientSecret = clientSecret;
        this.progress = progress;
    }

    /// <summary>Reads the Google OAuth client from the environment. Throws <see cref="DraftClientUnavailableException"/> saying what to set when it is missing.</summary>
    public static GmailDraftClient FromEnvironment(TextWriter progress)
    {
        string? id = Environment.GetEnvironmentVariable(ClientIdVariable);
        string? secret = Environment.GetEnvironmentVariable(ClientSecretVariable);
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(secret))
        {
            throw new DraftClientUnavailableException(
                $"Gmail is not set up: set {ClientIdVariable} and {ClientSecretVariable} to a Google OAuth \"Desktop app\" client (see README), or use --dry-run");
        }

        return new GmailDraftClient(id.Trim(), secret.Trim(), progress);
    }

    /// <summary>Connects on first use. A failed sign-in is remembered, so later drafts fail fast instead of opening the browser again.</summary>
    public async Task<DraftResult> CreateDraftAsync(DraftRequest draft, CancellationToken cancellationToken)
    {
        connection ??= ConnectAsync(cancellationToken);
        McpDraftClient draftClient = await connection;
        return await draftClient.CreateDraftAsync(draft, cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        if (client is not null)
        {
            await client.DisposeAsync();
        }
    }

    private async Task<McpDraftClient> ConnectAsync(CancellationToken cancellationToken)
    {
        LoopbackAuthorization authorization = new();
        HttpClientTransport transport = new(new HttpClientTransportOptions
        {
            Endpoint = new Uri(Endpoint),
            Name = "gmail",
            OAuth = new ClientOAuthOptions
            {
                ClientId = clientId,
                ClientSecret = clientSecret,
                RedirectUri = authorization.RedirectUri,
                Scopes = [DraftsCreateScope],
                AuthorizationCallbackHandler = (context, token) => authorization.AuthorizeAsync(context, progress, token)!,
            },
        });

        client = await McpClient.CreateAsync(transport, cancellationToken: cancellationToken);
        return new McpDraftClient(new AllowlistedToolCaller(CallServerAsync));
    }

    private async Task<string> CallServerAsync(string toolName, IReadOnlyDictionary<string, object?> arguments, CancellationToken cancellationToken)
    {
        CallToolResult result = await client!.CallToolAsync(toolName, arguments, cancellationToken: cancellationToken);
        string text = result.StructuredContent is { } structured
            ? structured.GetRawText()
            : string.Join('\n', result.Content.OfType<TextContentBlock>().Select(block => block.Text));

        return result.IsError == true ? throw new InvalidOperationException($"Gmail reported an error: {text}") : text;
    }
}
