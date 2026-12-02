# actiontrack: Task plan

Status: approved. T1 to T13 done on 2026-12-02. One manual check is left: a real Gmail draft (see the end of this file).
Rule: a task is done only when its tests pass (`dotnet test`) and the traceability table at the bottom lists the code and test names.

## Order

Runnable CLI first (ingest, list, done, followup dry-run), then real Gmail drafts. The Gmail spike (T0) runs first because it needs you to set up Google credentials and can take time; T1 onward do not wait for it.

| Id | Task | Requirements | Depends on | Done when |
|----|------|--------------|------------|-----------|
| T0 | Gmail spike: throwaway console program connects to the Gmail MCP server, lists tools, records the `create_draft` argument schema, creates one draft to yourself. Update design section 8. | D2, FUP-4 | your Google OAuth client | Draft visible in Gmail drafts; schema recorded; nothing sent. **Done in part:** connection, tool list and schema confirmed without signing in; the real draft is the manual check below. |
| T1 | Scaffold solution, three projects, test project, copy sample notes and a roster into fixtures. `dotnet build` and `dotnet test` run green with a placeholder test. | - | - | Build and test pass |
| T2 | `DueDateResolver` and due-phrase extraction | DATE, AC-DATE-1..6 | T1 | Table-driven tests for every row in design section 5 pass |
| T3 | `Roster`, `PersonResolver` | PPL-1, PPL-2 | T1 | AC-PPL-1a, 2a, 2b pass |
| T4 | `NoteReader`, `NoteMetadataParser` | ING-2, ING-3 | T1 | AC-ING-2a..2f pass on the fixture files |
| T5 | `LineScanner` | ING-4 | T1 | AC-ING-4a..4d pass |
| T6 | `ItemLineParser` | ING-5 | T2, T3, T5 | AC-ING-5a, 5b pass |
| T7 | `ItemKey`, `ItemId`, `ItemMerger` | DUP-1, DUP-2, ING-6, STO-2 | T6 | AC-DUP-1a..1c, 2a, AC-ING-6a..6d, AC-STO-2a pass |
| T8 | `DataStore`, `IngestService`, `ingest` command, summary report. **Gate 1: you run `actiontrack ingest` on the sample notes.** | ING-1..8, STO-1,3, NFR-3..5 | T4, T7 | AC-ING-1a, 3a, 7a pass; summary matches hand-counted fixture expectations |
| T9 | `StatusCalculator`, `ItemQuery`, `list` command | LST-1..3 | T8 | AC-LST-1..4 pass |
| T10 | `done` command | DON-1..3 | T8 | Tests for done, unknown id (exit 1), already done, case-insensitive id pass. **Gate 2: you run ingest, list, done.** |
| T11 | `EmailComposer`, `FollowupService`, `IDraftClient`, `DryRunDraftClient`, `followup --dry-run` | FUP-1..3, 5, 7 | T9 | AC-FUP-2a passes; composer output matches the design section 7 example; dry run prints all emails |
| T12 | `McpDraftClient`, `ToolAllowlist`, real `followup`, failure handling. **Gate 3: you run `followup` and see drafts in Gmail.** | FUP-4, FUP-6, D2 | T0, T11 | AC-FUP-4a, 4b pass (fake MCP server); real drafts appear; nothing sent |
| T13 | CLI end-to-end tests, exit codes, help text. Fill the traceability table below. Final run of all commands on the sample folder. | NFR-1, NFR-2, all | T10, T12 | Every requirement has a code reference and a passing test |

T2, T3, T4 and T5 are independent and can be done in any order.

## Approval gates

1. Approve this plan and `02-design.md` (now).
2. After T8, T10 and T12 I stop and show you the working command output before going on.
3. Any behaviour that the spec does not cover is brought to you as a question, not decided in code.

## Traceability

Code paths are under `code/src/ActionTrack.Core` unless noted. Test names are in `05-tests.md`.

| Requirement | Task | Code | Tests |
|-------------|------|------|-------|
| ING-1..3 | T4, T8 | `Notes/NoteReader.cs`, `Notes/NoteMetadataParser.cs`, `Ingest/IngestService.cs` | `NoteReaderAndMetadataTests`, `IngestServiceTests`, `IngestCommandTests` |
| ING-4 | T5 | `Notes/LineScanner.cs`, `Notes/ScannedLines.cs` | `LineScannerTests` |
| ING-5 | T6 | `Items/ItemLineParser.cs`, `Items/ParsedMention.cs` | `ItemLineParserTests` |
| ING-6 | T7 | `Items/ItemMerger.cs` | `ItemMergerTests` |
| ING-7, ING-8 | T8 | `Ingest/IngestService.cs`, `Reporting/IngestReportWriter.cs` | `IngestServiceTests`, `IngestReportWriterTests` |
| PPL-1, PPL-2 | T3 | `People/Roster.cs`, `People/PersonResolver.cs`, `People/OwnerResolution.cs` | `RosterTests`, `PersonResolverTests` |
| DATE | T2 | `Dates/DueDateResolver.cs`, `Dates/DuePhraseExtractor.cs` | `DueDateResolverTests`, `DuePhraseExtractorTests` |
| DUP-1, DUP-2 | T7 | `Items/ItemKey.cs`, `Items/ItemMerger.cs` | `ItemKeyAndIdTests`, `ItemMergerTests` |
| STO-1..3 | T7, T8 | `Storage/DataStore.cs`, `Items/ItemId.cs` | `DataStoreTests`, `ItemKeyAndIdTests`, `IngestServiceTests` |
| LST-1..3 | T9 | `Items/StatusCalculator.cs`, `Items/ItemQuery.cs`, `Reporting/ListTableWriter.cs`, `Cli/Commands/ListCommand.cs` | `StatusCalculatorTests`, `ItemQueryTests`, `ListCommandTests` |
| DON-1..3 | T10 | `Items/ItemCompletion.cs`, `Cli/Commands/DoneCommand.cs` | `ItemCompletionTests`, `DoneCommandTests` |
| FUP-1..3, 5, 7 | T11 | `Followup/FollowupService.cs`, `Followup/EmailComposer.cs`, `Followup/DryRunDraftClient.cs`, `Cli/Commands/FollowupCommand.cs` | `FollowupServiceTests`, `EmailComposerTests`, `FollowupCommandTests` |
| FUP-4, FUP-6 | T0, T12 | `Followup/IDraftClient.cs`, `Gmail/ToolAllowlist.cs`, `Gmail/AllowlistedToolCaller.cs`, `Gmail/McpDraftClient.cs`, `Gmail/GmailDraftClient.cs` | `GmailSafetyTests`, `FollowupServiceTests`, `FollowupCommandTests` |
| NFR-1..5 | T8, T13 | `Cli/CliApp.cs`, `Cli/ExitCodes.cs`, `Cli/GlobalOptions.cs` | `CliEndToEndTests`, `IngestServiceTests` |

## What I need from you

- For T0 and T12: a Google Cloud OAuth client id and secret with the Gmail MCP API enabled and your account as a test user. I can walk you through it when we reach T0.
- Before T3 fixtures: the real roster (names and emails) is not needed for tests, I'll use fake addresses. For real use you supply `people.json`.

## Manual check still open

A real draft in Gmail. Set the two environment variables from README, run `followup --owner <name>`, sign in, and look for the draft in Gmail drafts. Nothing in this repository can do that sign-in for you.
