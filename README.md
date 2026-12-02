# actiontrack

A command-line tool for meeting notes. It reads markdown notes, keeps one record per action item, and drafts a follow-up email per owner in Gmail. It never sends email.

Written in C# on .NET 10.

## What is in this repo

| Folder | Contents |
|--------|----------|
| `code/` | The tool: source, tests, solution file |
| `specs/` | Requirements, design, task plan, implementation plan, test specification |
| `conversations/` | The conversations behind each spec file and each build step |

`CLAUDE.md` holds the working rules and code conventions for this project.

## Commands

```powershell
cd code
dotnet run --project src/ActionTrack.Cli -- <command>
```

| Command | What it does |
|---------|--------------|
| `ingest [folder]` | Reads every `.md` note in the folder (default `./notes`), stores the action items, prints a summary of what was skipped and why |
| `list` | Shows items. Filters: `--owner`, `--status open\|done\|overdue`, `--due-before yyyy-mm-dd` |
| `done <id>` | Marks one item done |
| `followup` | One draft email per owner with open or overdue items. `--dry-run` prints them instead. `--owner` limits it to one person |

Options for every command: `--data <file>` (default `./actiontrack.json`) and `--today yyyy-mm-dd` (or the `ACTIONTRACK_TODAY` variable) to pretend it is another day. "Overdue" is worked out from today's date each time, never stored.

People come from a `people.json` beside the data file, or `--roster <file>`:

```json
[
  { "name": "Priya Nair", "email": "priya.nair@example.com" },
  { "name": "Meera",      "email": "meera@example.com" }
]
```

A name may be a single word. A bare "Priya" in a note, when the roster has two Priyas, is never guessed: the item is listed as ambiguous and left out of emails until the notes say "Priya N." or "Priya Nair".

Example:

```powershell
dotnet run --project src/ActionTrack.Cli -- ingest ../notes
dotnet run --project src/ActionTrack.Cli -- list --status overdue --owner Karan
dotnet run --project src/ActionTrack.Cli -- followup --dry-run
```

## Build and test

```powershell
cd code
dotnet build
dotnet test
```

239 tests pass. The tests run against 36 sample notes in `code/tests/ActionTrack.Tests/Fixtures/notes`, including empty, binary and undated files, duplicates, and two people sharing a first name.

## Gmail drafts

`followup` calls Google's Gmail MCP server (`https://gmailmcp.googleapis.com/mcp/v1`) and uses one tool, `create_draft`. Three things keep it from sending:

- The code has a fixed allowlist of one tool name. Calls to `send_message`, `reply`, `forward` or anything else are refused before they leave the program.
- The draft interface has a single method, `CreateDraftAsync`.
- Sign-in asks Google for the `gmail.drafts.create` scope only, which cannot send mail.

To use it you need a Google OAuth client of type "Desktop app" from a Google Cloud project that has the Gmail MCP API enabled, with your Google account added as a test user. Then:

```powershell
$env:ACTIONTRACK_GOOGLE_CLIENT_ID = "<client id>"
$env:ACTIONTRACK_GOOGLE_CLIENT_SECRET = "<client secret>"
dotnet run --project src/ActionTrack.Cli -- followup --owner Karan
```

A browser window opens for Google sign-in. The drafts then appear in Gmail under Drafts. Credentials are read from the environment and are never written to disk.

Status of this part: the code and its safety tests are done, and the connection to Google's server and its tool list were checked. A real draft has not yet been created, because that needs a Google sign-in. Use `--dry-run` to see exactly what would be drafted.

## Known limits

- Only `- [ ]` and `- [x]` / `- [X]` lines count as items. `*` and `+` bullets, tables and `ACTION:` lines are reported as not parsed.
- Due dates resolve from the meeting date using the rules in `specs/01-requirements.md`. A "by ..." phrase it cannot read is reported and the item gets no due date.
- Each `followup` run signs in again; no token is cached.
