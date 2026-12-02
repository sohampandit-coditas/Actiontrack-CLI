# actiontrack: Design

Status: approved and built. Implements `01-requirements.md` (v2). Section 8 was updated after probing Google's Gmail server on 2026-12-02.
Decisions from you: .NET 10, System.CommandLine, xUnit, official `ModelContextProtocol` C# SDK, project in `Desktop\actiontrack`.

## 1. Solution layout

```
actiontrack/
  specs/                     01-requirements.md ... 05-tests.md
  conversations/             one record per spec file and build step
  code/
    actiontrack.sln
    Directory.Build.props
    src/
      ActionTrack.Core/      no I/O libraries beyond System.IO and System.Text.Json
      ActionTrack.Gmail/     MCP adapter, only project that references ModelContextProtocol
      ActionTrack.Cli/       System.CommandLine commands, composition root
    tests/
      ActionTrack.Tests/     xUnit
        Fixtures/notes/      copy of the 36 sample files (binary file kept as-is)
        Fixtures/people.json roster used by tests
```

Dependency direction: Cli -> Gmail -> Core. Core knows nothing about Gmail or the console.

## 2. Components (all in Core unless stated)

| Component | Responsibility | Requirements |
|-----------|----------------|--------------|
| `NoteReader` | Reads one file as UTF-8. Rejects empty files, files with NUL bytes or invalid UTF-8. | ING-2 |
| `NoteMetadataParser` | Finds meeting date (`Date:` line or YAML front matter) and attendees. Returns date or a reason. | ING-2 |
| `LineScanner` | Walks note lines with a small state machine (in fence, in HTML comment). Skips blockquote lines. Yields checkbox lines `- [ ]` / `- [x]` / `- [X]` with line numbers. Yields "not parsed" lines: `* [ ]`, `+ [ ]`, table data rows (line starts with `\|`, not a header or separator row), `ACTION:` lines. | ING-4 |
| `ItemLineParser` | Splits text at the first " to " into owner and task. Applies placeholder and compound-owner rules. Calls `DueDateResolver`. | ING-5 |
| `DueDateResolver` | Pure function (phrase, meetingDate) -> date or none. Table in section 5. | DATE |
| `PersonResolver` | Resolves an owner string against the roster. Returns Resolved(person), Ambiguous, Unknown or None. Pure. | PPL-2 |
| `Roster` | Loads `people.json`. | PPL-1 |
| `ItemKey` | Builds the dedupe key. | DUP-1 |
| `ItemMerger` | Folds mentions into items, ordered by meeting date then file name. Computes note status, due date, sources. | DUP-2, ING-6 |
| `ItemId` | Stable short id from the key. | STO-2 |
| `DataStore` | Loads and saves `actiontrack.json`. Writes to a temp file then replaces, so a crash cannot corrupt the data. | STO-1,3 |
| `StatusCalculator` | (item, today) -> done / overdue / open. | LST-2 |
| `ItemQuery` | Applies `--owner`, `--status`, `--due-before`, sorts. | LST-1,3 |
| `IngestService` | Orchestrates one ingest and builds the `IngestReport`. | ING-1,3,7,8 |
| `EmailComposer` | Items -> `DraftRequest` (to, subject, body). Pure. | FUP-3 |
| `FollowupService` | Groups by owner, applies exclusions, calls `IDraftClient`. | FUP-1,2,5,6,7 |
| `IClock` | Today's date. `SystemClock` and `FixedClock` (from `--today` / `ACTIONTRACK_TODAY`). | D10, NFR-5 |
| `IDraftClient` (Core) | One method: `CreateDraftAsync(DraftRequest)`. It has no send method, so no caller can send. | FUP-4 |
| `McpDraftClient` (Gmail) | Implements `IDraftClient` with the MCP SDK, calling only `create_draft`. | D2, FUP-4 |
| `DryRunDraftClient` (Core) | Implements `IDraftClient` by printing. | FUP-5 |

## 3. Data model

```json
{
  "version": 1,
  "items": [
    {
      "id": "AT-3f9a1c",
      "ownerText": "Priya N.",
      "personStatus": "resolved",          // resolved | ambiguous | unknown | none
      "person": "Priya Nair",              // only when resolved
      "task": "send revised quote to Acme",
      "dueDate": "2026-09-11",             // yyyy-mm-dd or null
      "duePhrase": "Friday",               // original words or null
      "mentions": [
        { "file": "2026-09-08-quote-portal-weekly.md", "meetingDate": "2026-09-08", "completed": false, "dueDate": "2026-09-11" }
      ],
      "noteStatus": "open",                // status in most recent mention: open | done
      "cliDoneAt": null                    // set by `done`; sticky
    }
  ]
}
```

Rules:
- Final status = done if `cliDoneAt` is set or `noteStatus` is done, then overdue/open computed from the due date and today. Overdue and open are never stored (REQ-LST-2).
- Item `dueDate` = due date from the most recent mention that has one (REQ-DUP-2).
- Mentions are rebuilt from the notes on each ingest. `cliDoneAt` is copied from the old file by id (REQ-ING-7). Items whose notes vanished are kept as they were (REQ-STO-3).
- Output is sorted by id, indented, no volatile timestamps, so identical input gives an identical file (REQ-NFR-5). The ingest summary shows the time; the file does not store it.

## 4. Key algorithms

**Ingest pipeline** (per `.md` file, sorted by name): read -> metadata -> scan lines -> parse each checkbox line into a mention -> collect. After all files: merge mentions into items -> carry over `cliDoneAt` -> save -> report. A failure at the read or metadata step adds the file to "skipped" with a reason and continues. Any other exception in one file is caught, reported as "skipped: unexpected error <type>", and the run continues (REQ-NFR-4).

**Item key** = `ownerKey | normalisedTask`.
- `ownerKey`: resolved full name; `?ambiguous:<first name lowercase>`; `?unknown:<owner text lowercase>`; `?none`.
- `normalisedTask`: lowercase, remove everything except letters, digits and spaces, remove the words the/a/an, collapse spaces, after the due phrase is removed.

**Id** = `AT-` + first 6 hex characters of SHA-256 of the key. On a collision with a different key inside one run, both extend to 8 characters; a unit test covers it.

**Owner parse** (first " to ", case-insensitive):
- Left side is a placeholder (everyone, someone, anyone, team, tbd) -> `none`.
- Left side contains `&`, ` and `, `(` or `,` -> compound: `unknown`, owner text as written (O2).
- Otherwise left side goes to `PersonResolver`.
- No " to": no owner, whole text is the task, reported as "owner not parsed".

**PersonResolver**, in order: full-name match; first name + initial where the initial matches exactly one roster person of that first name; bare first name matching one roster person; bare first name matching two or more -> ambiguous; otherwise unknown. All comparisons are case-insensitive and ignore a trailing dot.

## 5. Due-date resolver

Extraction: scan the task text for the keywords ` by `, ` on `, ` for `, ` due `, ` from `, from the rightmost to the leftmost. The first keyword whose remainder resolves wins. The keyword and remainder (plus a trailing dash or comma before it) are removed from the task and stored in `duePhrase`. If none resolves but the rightmost keyword is `by`, the item is reported as "due phrase not understood" and the text is kept whole. Unresolved `on/for/from/due` phrases are plain task text.

Resolution (M = meeting date), tried in this order:

| Order | Pattern (case-insensitive) | Result |
|-------|---------------------------|--------|
| 1 | `yyyy-mm-dd` | as written |
| 2 | optional weekday + `d Mon` or `Mon d` (suffix st/nd/rd/th allowed; full or short month) | that day in M's year; weekday ignored |
| 3 | `mid-<month>` | 15th of that month, M's year |
| 4 | `end of next week` | Friday of the Mon-Sun week after M's |
| 5 | `end of month` | last day of M's month |
| 6 | `eod tomorrow` | M + 1 |
| 7 | `eod`, `end of day` | M |
| 8 | `tomorrow` | M + 1 |
| 9 | `next <weekday>` | that weekday in the week after M's week |
| 10 | `<weekday>` (full or 3 letters) | first such day on or after M |

Impossible dates (e.g. 31 Sep) resolve to nothing. Everything else resolves to nothing.

## 6. Commands (System.CommandLine)

Global options: `--data <path>` (default `./actiontrack.json`), `--today <yyyy-mm-dd>` (default: `ACTIONTRACK_TODAY`, then system date).

| Command | Options | Notes |
|---------|---------|-------|
| `ingest [folder]` | `--roster <path>` | folder default `./notes`; roster default `people.json` beside the data file |
| `list` | `--owner`, `--status`, `--due-before` | `--status` is validated against open\|done\|overdue; bad values give exit 2 |
| `done <id>` | | exit 1 for unknown id |
| `followup` | `--owner`, `--dry-run`, `--roster` | |

Exit codes: 0 ok, 1 runtime failure, 2 usage error (System.CommandLine default for parse errors is mapped to 2).

`list` columns: ID, STATUS, OWNER, DUE, TASK, SRC (count). Empty owner or due prints `-`. An ambiguous owner prints as `Priya (ambiguous)`, an unknown one as written with `?`.

## 7. Follow-up email

Subject: `Action items: 2 overdue, 3 open`. Body (plain text):

```
Hi Karan,

Overdue:
- Export last quarter invoices (due 2026-09-10, 52 days overdue, from billing migration sync 2026-09-03)

Open:
- Send Acme the revised pricing sheet (due 2026-12-10)
- Prepare the board finance slide (no due date)

Reply with anything that is done or blocked.
```

Greeting uses the roster first name. Items sorted by due date. Source is the first mention's file name without date prefix and extension. Counts are omitted from the subject when zero. No sender name; the draft is sent from the Gmail account that owns it, and the tool does not send.

## 8. Gmail adapter

Facts checked against Google's server on 2026-12-02 (tool list and metadata are readable without signing in):

- Endpoint `https://gmailmcp.googleapis.com/mcp/v1`, a stateless MCP server. The tool list has 30 tools, including `create_draft`, `send_message`, `reply` and `forward`.
- `create_draft` takes `to` (list of addresses), `cc`, `bcc`, `subject`, `body` (plain text), `htmlBody`, `includeSignature`, `replyToMessageId`, `attachments`. It returns the draft `id`, `threadId` and `viewUrl`.
- Google lists the narrow scope `gmail.drafts.create` among the scopes it supports. It cannot send mail.
- Google has no dynamic client registration for this server, so a Google Cloud OAuth client of type "Desktop app" is needed.

How the code uses it:

- `McpDraftClient` calls `create_draft` with `to` (one address), `subject` and `body` only.
- Every call goes through `AllowlistedToolCaller`, which checks `ToolAllowlist` (exactly `create_draft`) before anything leaves the program. Any other name, including the send tools, throws `ToolNotAllowedException`.
- `GmailDraftClient` connects on the first draft with the SDK's HTTP transport and OAuth. It signs in through the browser with a loopback redirect, asking for the `gmail.drafts.create` scope only.
- Credentials come from `ACTIONTRACK_GOOGLE_CLIENT_ID` and `ACTIONTRACK_GOOGLE_CLIENT_SECRET`. Nothing is stored in the repository and no token is cached; each `followup` run signs in once.
- A failed connection is remembered for the run, so every owner fails fast and the browser does not reopen.
- A failure for one owner is recorded and the rest continue (REQ-FUP-6); the exit code is 1.

Not yet verified: the sign-in and a real `create_draft` call. If Google rejects the narrow scope for `create_draft`, the one-line fallback is `gmail.compose`; the allowlist still blocks every send.

## 9. Test strategy

| Level | What | Covers |
|-------|------|--------|
| Unit | Each pure component with table-driven tests | DATE, PPL, DUP, ING-4,5, STO-2, LST-2, FUP-3 |
| Fixture | Run `IngestService` on `Fixtures/notes` with `Fixtures/people.json`; assert the skipped list, unparsed lines list, and specific items named in the ACs | ING-1..8, DUP, PPL |
| Golden | Ingest twice; files identical (NFR-5, ING-7); `done` then re-ingest keeps done | ING-7 |
| CLI end to end | Invoke `Program` in-process with captured stdout/exit code and `--today` | LST, DON, NFR-2 |
| Safety | Recording fake MCP server: only `create_draft` called; `IDraftClient` has one member; `ToolAllowlist` rejects `send_*` names | FUP-4 |

Fixture test data: expected item counts are produced by hand from the notes while writing T8's tests and checked into the test file with a comment per number; they are not copied from program output.

## 10. Traceability

| Requirement | Design section | Component |
|-------------|----------------|-----------|
| ING-1..3, ING-7, ING-8 | 4 | `NoteReader`, `NoteMetadataParser`, `IngestService`, `DataStore` |
| ING-4 | 2, 4 | `LineScanner` |
| ING-5, ING-6 | 4 | `ItemLineParser`, `ItemMerger` |
| PPL-1, PPL-2 | 4 | `Roster`, `PersonResolver` |
| DATE | 5 | `DueDateResolver` |
| DUP-1, DUP-2 | 3, 4 | `ItemKey`, `ItemMerger` |
| STO-1..3 | 3 | `DataStore`, `ItemId` |
| LST-1..3 | 6 | `StatusCalculator`, `ItemQuery` |
| DON-1..3 | 6 | `done` command, `DataStore` |
| FUP-1..3, 5..7 | 7 | `FollowupService`, `EmailComposer` |
| FUP-4 | 2, 8 | `IDraftClient`, `ToolAllowlist` |
| NFR-1..5 | 3, 6, 9 | all |
