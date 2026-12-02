using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using ModelContextProtocol.Authentication;

namespace ActionTrack.Gmail;

/// <summary>Signs the user in through their browser and catches Google's redirect on a local port. Runs once per `followup`.</summary>
internal sealed class LoopbackAuthorization
{
    private const string CallbackPath = "/callback";
    private const string DonePage = "<html><body><p>Signed in. You can close this tab and return to the terminal.</p></body></html>";

    private readonly int port = FreePort();

    public Uri RedirectUri => new($"http://127.0.0.1:{port}{CallbackPath}");

    /// <summary>Opens the sign-in page, waits for the redirect, and returns the code, state and issuer Google sent back.</summary>
    public async Task<AuthorizationResult> AuthorizeAsync(AuthorizationCallbackContext context, TextWriter progress, CancellationToken cancellationToken)
    {
        using HttpListener listener = new();
        listener.Prefixes.Add($"http://127.0.0.1:{port}/");
        listener.Start();

        progress.WriteLine("Opening your browser to sign in to Google. If nothing opens, visit:");
        progress.WriteLine(context.AuthorizationUri);
        OpenBrowser(context.AuthorizationUri);

        using CancellationTokenRegistration stopWaiting = cancellationToken.Register(listener.Stop);
        HttpListenerContext request = await listener.GetContextAsync();
        await ReplyAsync(request.Response);

        System.Collections.Specialized.NameValueCollection query = request.Request.QueryString;
        string? code = query["code"];
        if (string.IsNullOrEmpty(code))
        {
            throw new InvalidOperationException($"Google sign-in did not return a code (error: {query["error"] ?? "none given"})");
        }

        return new AuthorizationResult { Code = code, State = query["state"], Iss = query["iss"] };
    }

    private static async Task ReplyAsync(HttpListenerResponse response)
    {
        byte[] page = System.Text.Encoding.UTF8.GetBytes(DonePage);
        response.ContentType = "text/html; charset=utf-8";
        response.ContentLength64 = page.Length;
        await response.OutputStream.WriteAsync(page);
        response.Close();
    }

    private static void OpenBrowser(Uri url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Exception error) when (error is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // The URL was already printed above, so the user can open it by hand.
        }
    }

    private static int FreePort()
    {
        TcpListener probe = new(IPAddress.Loopback, 0);
        probe.Start();
        int freePort = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        return freePort;
    }
}
