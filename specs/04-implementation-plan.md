# actiontrack: Implementation plan

Status: DRAFT v1, awaiting approval. No further code is written until you approve this.
Refines `03-tasks.md`: same tasks and ids, now with files, public API, tests and risks for each.
Size tier: Ordinary (wrong output is user-visible, no money or security data), except T12 (Gmail drafts, "never sends"), which is Critical and gets the allowlist and safety tests.

## 0. Work already done before you asked for this plan

| Task | State | Evidence |
|------|-------|----------|
| T1 scaffold | Done | `dotnet build`: 0 warnings, 0 errors. Solution with Core, Gmail, Cli, Tests; 36 sample notes and `people.json` in `code/tests/ActionTrack.Tests/Fixtures`; `Directory.Build.props` (nullable, warnings as errors). |
| T2 dates | Done | `Dates/DueDateResolver.cs`, `Dates/DuePhraseExtractor.cs`, two test files. `dotnet test`: 39 passed, 0 failed. |
| T3 | Not started | The file write failed; nothing exists. |

If you want T2 redone under this plan, say so; otherwise it stands, and you can review it in section 3.

## 1. Conventions for all tasks

- **Layout:** `code/src/ActionTrack.Core/<Area>/<Type>.cs`, one public type per file, namespace `ActionTrack.Core.<Area>`. Tests mirror it under `code/tests/ActionTrack.Tests/<Area>/`.
- **Style:** `sealed` by default, records for values, `readonly`/`init`, nullable annotations honest, no abbreviations, doc comment (max 30 words) on every public member that crosses a file, no magic values.
- **Errors:** expected failures (bad note, bad roster) return or report, they do not throw across components. Only the CLI turns problems into exit codes.
- **Tests first for pure logic:** each task writes its failing tests from the AC list, then code. Expected values are worked out by hand from the notes or a calendar, never copied from program output.
- **Done means:** `dotnet build` 0 warnings, `dotnet test` all green, numbers quoted, and the traceability table in `03-tasks.md` updated with real code and test names.
- **No scope creep:** anything the spec doesn't cover becomes a question to you.

## 2. Build sequence and gates

```
T1 -> T2 -+
    T3 -+-> T6 -> T7 -> T8 --Gate 1--> T9 -> T10 --Gate 2--> T11 -> T12 --Gate 3--> T13
    T4 -+                     
    T5 -+
 T0 (Gmail spike) runs in parallel once you have Google credentials; it must finish before T12.
```

At each gate I stop, show you the command output, and wait for your go-ahead.

## 3. Task details

### T2 (done): dates
- Files: `Dates/DueDateResolver.cs` (`DateOnly? Resolve(string phrase, DateOnly meeting)`), `Dates/DuePhraseExtractor.cs` (`DueExtraction Extract(string taskText, DateOnly meeting)`, record `DueExtraction(TaskText, DuePhrase, DueDate, ByPhraseNotUnderstood)`).
- Tests: 23 resolver rows (calendar-checked), 5 negative rows, 7 extraction rows from real sample lines, no-phrase, unresolvable `for`, unresolvable `by`.
- Known limit: a year-less date is always in the meeting's year (spec REQ-DATE).

### T3: roster and person resolver
- Files: `People/Person.cs`, `People/Roster.cs` (`LoadOrEmpty(path)`, `FromJson(json)`, `RosterException`), `People/OwnerResolution.cs` (enum `OwnerKind { Resolved, Ambiguous, Unknown, None }` plus record), `People/PersonResolver.cs` (`OwnerResolution Resolve(string ownerText)`).
- Rules: exactly design section 4. Missing roster file gives an empty roster (all owners unknown). Bad JSON, a blank name or a duplicate name throws `RosterException` with the file name.
- Tests: AC-PPL-1a, 2a, 2b; case-insensitive; "Priya N" without the dot; one-word roster names; initial that matches two people (ambiguous); unknown name; duplicate-name roster rejected; empty roster.

### T4: note reader and metadata
- Files: `Notes/NoteReader.cs` (`NoteReadResult` = text or skip reason), `Notes/NoteMetadata.cs`, `Notes/NoteMetadataParser.cs`.
- Rules: reject empty or whitespace-only files, files containing a NUL byte, and invalid UTF-8 (decode with a throwing decoder). Date from a `Date:` line or YAML front matter `date:`; formats `yyyy-MM-dd`, `d MMMM yyyy`, `dddd, d MMMM yyyy`. Attendees from an `Attendees:` line (comma list) or front matter list `[a, b]`; absent is allowed.
- Tests: AC-ING-2a..2f against the real fixture files; front-matter variants; unparseable date reason text names the value.

### T5: line scanner
- Files: `Notes/LineScanner.cs`, `Notes/ScannedLine.cs` (`CheckboxLine(LineNumber, Completed, Text)`, `UnparsedLine(LineNumber, Kind, Text)` with kinds `AsteriskOrPlusBullet`, `TableRow`, `ActionPrefix`).
- Rules: state machine for fenced blocks (``` and ~~~) and `<!-- -->` comments (single and multi-line); lines starting `>` skipped; checkbox regex `^\s*-\s\[( |x|X)\]\s+(.+)$`; table data rows (start with `|`, not a header or `---` separator); `ACTION:` prefix; `*`/`+` checkbox bullets.
- Tests: AC-ING-4a..4d on the real incident, security and offsite notes; unclosed fence; comment opening and closing on separate lines; indented nested item parses.

### T6: item line parser
- Files: `Items/ParsedMention.cs`, `Items/ItemLineParser.cs` (`ParsedMention Parse(CheckboxLine, NoteMetadata, PersonResolver)`).
- Rules: design section 4 "Owner parse": first " to ", placeholder owners (everyone, someone, anyone, team, tbd) give None, compound owners (`&`, ` and `, `(`, `,`) give Unknown with the text as written, no " to" gives None plus an "owner not parsed" flag. Then `DuePhraseExtractor` on the task.
- Tests: AC-ING-5a, 5b; "Priya N. to ..."; "Anita & Rahul to ..."; "Lena (with Priya) to ..."; a task containing "to" later in the sentence.

### T7: key, id, merger
- Files: `Items/ItemKey.cs`, `Items/ItemId.cs`, `Items/ActionItem.cs`, `Items/Mention.cs`, `Items/ItemMerger.cs`.
- Rules: design sections 3 and 4. Mentions ordered by meeting date then file name; note status = latest mention's status; due date = latest mention that has one; id = `AT-` + 6 hex of SHA-256 of the key, extended to 8 on collision.
- Tests: AC-DUP-1a..1c, 2a, AC-ING-6a..6d, AC-STO-2a; collision extension with a forced collision; same-day mentions ordered by file name.

### T8: store, ingest, `ingest` command (Gate 1)
- Files: `Storage/DataStore.cs` (load, save via temp file + replace, `cliDoneAt` carry-over), `Ingest/IngestService.cs`, `Ingest/IngestReport.cs`, `Reporting/IngestReportWriter.cs`, CLI `Program.cs`, `Commands/IngestCommand.cs`, `Common/GlobalOptions.cs`, `Time/IClock.cs` + `SystemClock`/`FixedClock`.
- Rules: REQ-ING-1..8, REQ-STO-1, 3, NFR-3..5. A per-file catch-all reports "skipped: unexpected error <type>" so no file can crash a run.
- Tests: fixture ingest with hand-counted expectations (skipped list of 4, items named in the ACs, unparsed-line list); ingest twice gives byte-identical files; done carried over; notes folder is never modified (file hashes before and after).
- Gate 1: you run `dotnet run --project code/src/ActionTrack.Cli -- ingest <notes folder>` and review the summary.

### T9: status and list
- Files: `Items/StatusCalculator.cs`, `Items/ItemQuery.cs`, `Commands/ListCommand.cs`, `Reporting/ListTableWriter.cs`.
- Tests: AC-LST-1..4, bad `--status` gives exit 2, sorting, `-` for empty cells, "(ambiguous)" label.

### T10: done (Gate 2)
- Files: `Commands/DoneCommand.cs`.
- Tests: marks done and survives re-ingest, unknown id gives exit 1 with no change, already done gives exit 0, id case-insensitive.
- Gate 2: you run ingest, list, done on the sample.

### T11: composer, followup service, dry run
- Files: `Followup/DraftRequest.cs`, `Followup/IDraftClient.cs` (single method), `Followup/DryRunDraftClient.cs`, `Followup/EmailComposer.cs`, `Followup/FollowupService.cs`, `Commands/FollowupCommand.cs`.
- Tests: AC-FUP-2a, composer output equals the design section 7 example, `--owner` filter, owners without email skipped and reported, per-owner output line.

### T12: Gmail adapter, real drafts (Gate 3). Critical tier.
- Files: `code/src/ActionTrack.Gmail/ToolAllowlist.cs`, `McpDraftClient.cs`; CLI wiring selects it unless `--dry-run`.
- Rules: only `create_draft` can be called; failure of one owner does not stop others, exit 1 at the end; credentials from `ACTIONTRACK_GOOGLE_CLIENT_ID` / `ACTIONTRACK_GOOGLE_CLIENT_SECRET`, never stored.
- Tests: AC-FUP-4a (fake MCP server records tool names), AC-FUP-4b (`IDraftClient` has one member; allowlist rejects `send_message`, `send_draft`, `forward` and any other name), failure-path continues.
- Gate 3: you run `followup` and see the drafts in Gmail, unsent.

### T13: end to end and traceability
- In-process CLI tests with captured output, exit codes (0, 1, 2), `--help` text; fill the traceability table; run all four commands on the sample folder and report.

### T0: Gmail spike (parallel)
- Throwaway console program in `spikes/GmailSpike/` (not part of the solution). Connects, lists tools, writes the `create_draft` schema into design section 8, creates one draft to you. Needs your Google OAuth client first. Deleted after T12.

## 4. Risks and how the plan handles them

| Risk | Handling |
|------|----------|
| Gmail MCP needs OAuth setup I can't verify | T0 first; T12 blocked on it; everything else independent. |
| `create_draft` argument names unknown | Read in T0, design updated before T12. |
| Date phrases in the sample I haven't foreseen | T8 fixture test lists every "due phrase not understood" item; you see them at Gate 1. |
| Hand-counted expectations wrong | Counts are derived from the notes in the test file with a comment per number; you can audit them. |
| `[x]` and duplicate rules interact with the ambiguous-Priya rule | Covered by named ACs (AC-DUP-1a, AC-ING-6a..6d); the ingest summary prints ambiguous counts. |

## 5. Decisions I need from you

1. Approve this plan as written, or tell me what to change.
2. Keep T1 and T2 as built, or redo them after you review section 3.
3. Do you want a `README.md` with run instructions added in T13? (Default: yes, short.)
