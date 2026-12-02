using System.Reflection;
using ActionTrack.Core.Followup;
using ActionTrack.Core.People;
using ActionTrack.Gmail;
using ActionTrack.Tests.Items;

namespace ActionTrack.Tests.Gmail;

/// <summary>
/// Covers REQ-FUP-4 (AC-FUP-4a, AC-FUP-4b): the program can only create drafts and can never send.
/// The recording ToolCall stands in for the Gmail server; no test contacts Gmail.
/// </summary>
public sealed class GmailSafetyTests
{
    private sealed class RecordingServer
    {
        public List<(string Tool, IReadOnlyDictionary<string, object?> Arguments)> Calls { get; } = new();

        public Task<string> Handle(string tool, IReadOnlyDictionary<string, object?> arguments, CancellationToken cancellationToken)
        {
            Calls.Add((tool, arguments));
            return Task.FromResult($$"""{ "id": "r{{Calls.Count}}", "threadId": "t", "viewUrl": "https://mail.example.test/d" }""");
        }
    }

    [Fact]
    public void The_allowlist_holds_exactly_create_draft_AC_FUP_4b()
    {
        Assert.Equal(["create_draft"], ToolAllowlist.AllowedTools);
    }

    [Theory]
    [InlineData("send_message")]
    [InlineData("send_draft")]
    [InlineData("send")]
    [InlineData("forward")]
    [InlineData("reply")]
    [InlineData("delete_message")]
    [InlineData("apply_sensitive_message_label")]
    [InlineData("Create_Draft")]
    [InlineData("create_draft ")]
    [InlineData("")]
    public void Any_other_tool_name_is_refused_before_anything_reaches_the_server_AC_FUP_4b(string toolName)
    {
        RecordingServer server = new();
        AllowlistedToolCaller caller = new(server.Handle);

        Assert.Throws<ToolNotAllowedException>(() => { _ = caller.CallAsync(toolName, new Dictionary<string, object?>(), CancellationToken.None); });
        Assert.Empty(server.Calls);
    }

    [Fact]
    public async Task A_full_follow_up_run_calls_only_create_draft_once_per_owner_AC_FUP_4a()
    {
        RecordingServer server = new();
        FollowupService service = new(new McpDraftClient(new AllowlistedToolCaller(server.Handle)));
        Roster roster = Roster.FromJson("""
            [{ "name": "Karan Joshi", "email": "karan@example.test" }, { "name": "Meera Iyer", "email": "meera@example.test" }]
            """);

        FollowupReport report = await service.RunAsync(
            [TestItems.Make("AT-1", "Karan Joshi", due: "2026-09-01"), TestItems.Make("AT-2", "Meera Iyer")],
            roster, new DateOnly(2026, 10, 1), null, CancellationToken.None);

        Assert.Equal(2, server.Calls.Count);
        Assert.All(server.Calls, call => Assert.Equal("create_draft", call.Tool));
        Assert.Equal(["r1", "r2"], report.Drafts.Select(draft => draft.DraftId));
    }

    [Fact]
    public async Task A_draft_carries_one_recipient_a_subject_and_a_plain_text_body_and_nothing_else()
    {
        RecordingServer server = new();
        McpDraftClient client = new(new AllowlistedToolCaller(server.Handle));

        await client.CreateDraftAsync(new DraftRequest("karan@example.test", "Action items: 1 open", "Hi Karan,"), CancellationToken.None);

        IReadOnlyDictionary<string, object?> arguments = Assert.Single(server.Calls).Arguments;
        Assert.Equal(["body", "subject", "to"], arguments.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(new[] { "karan@example.test" }, arguments["to"]);
        Assert.Equal("Action items: 1 open", arguments["subject"]);
        Assert.Equal("Hi Karan,", arguments["body"]);
    }

    [Fact]
    public void The_draft_interface_has_a_single_method_and_it_is_not_a_send_AC_FUP_4b()
    {
        MethodInfo method = Assert.Single(typeof(IDraftClient).GetMethods());

        Assert.Equal("CreateDraftAsync", method.Name);
    }

    [Fact]
    public void No_public_member_of_the_Gmail_project_is_named_like_a_send()
    {
        IEnumerable<string> names = typeof(McpDraftClient).Assembly.GetExportedTypes()
            .SelectMany(type => type.GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            .Select(member => member.Name);

        Assert.DoesNotContain(names, name => name.Contains("Send", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task A_missing_draft_id_in_the_reply_is_an_error_naming_what_came_back()
    {
        McpDraftClient client = new(new AllowlistedToolCaller((_, _, _) => Task.FromResult("""{ "threadId": "t" }""")));

        InvalidOperationException error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => client.CreateDraftAsync(new DraftRequest("a@x", "s", "b"), CancellationToken.None));

        Assert.Contains("did not return a draft id", error.Message);
        Assert.Contains("threadId", error.Message);
    }

    [Fact]
    public async Task A_reply_that_is_not_json_is_an_error_not_a_crash()
    {
        McpDraftClient client = new(new AllowlistedToolCaller((_, _, _) => Task.FromResult("Internal error")));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => client.CreateDraftAsync(new DraftRequest("a@x", "s", "b"), CancellationToken.None));
    }

    [Fact]
    public async Task A_server_error_reaches_the_caller_so_the_owner_is_reported_as_failed_REQ_FUP_6()
    {
        McpDraftClient client = new(new AllowlistedToolCaller((_, _, _) => throw new InvalidOperationException("Gmail reported an error: quota")));

        InvalidOperationException error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => client.CreateDraftAsync(new DraftRequest("a@x", "s", "b"), CancellationToken.None));

        Assert.Contains("quota", error.Message);
    }

    [Fact]
    public void Missing_Google_credentials_are_reported_with_what_to_set()
    {
        string? originalId = Environment.GetEnvironmentVariable(GmailDraftClient.ClientIdVariable);
        string? originalSecret = Environment.GetEnvironmentVariable(GmailDraftClient.ClientSecretVariable);
        try
        {
            Environment.SetEnvironmentVariable(GmailDraftClient.ClientIdVariable, null);
            Environment.SetEnvironmentVariable(GmailDraftClient.ClientSecretVariable, null);

            DraftClientUnavailableException error = Assert.Throws<DraftClientUnavailableException>(() => GmailDraftClient.FromEnvironment(TextWriter.Null));

            Assert.Contains(GmailDraftClient.ClientIdVariable, error.Message);
            Assert.Contains("--dry-run", error.Message);
        }
        finally
        {
            Environment.SetEnvironmentVariable(GmailDraftClient.ClientIdVariable, originalId);
            Environment.SetEnvironmentVariable(GmailDraftClient.ClientSecretVariable, originalSecret);
        }
    }
}
