# actiontrack

C# / .NET 10 command-line tool. Reads markdown meeting notes, tracks action items in a JSON file, drafts follow-up emails in Gmail (never sends).

## How we work: spec-driven

The specs are the source of truth. Code follows them, not the other way round.

- `specs/01-requirements.md`: what the tool does. Requirement ids `REQ-*`, acceptance criteria `AC-*`.
- `specs/02-design.md`: components, data model, rules.
- `specs/03-tasks.md`: task list `T0..T13` and the traceability table.
- `specs/04-implementation-plan.md`: per-task files, tests, risks.
- `specs/05-tests.md`: test rules, fixtures, and which test proves each `AC-*`. Update it in the same change as any test.

Rules:
1. Behaviour the specs do not cover is a question for the user, not a decision in code.
2. A change to behaviour starts with a spec edit (requirement, then design), then tests, then code.
3. Every test names the `AC-*` or `REQ-*` it proves, in its name or its summary comment.
4. When a task finishes, fill its row in the traceability table in `03-tasks.md` with real file and test names.
5. Stop at the gates in `03-tasks.md` (after T8, T10, T12) and show the user real command output.

## Commands

```powershell
cd code
dotnet build                         # must give 0 warnings (warnings are errors)
dotnet test                          # all tests must pass; quote the numbers when reporting
dotnet run --project src/ActionTrack.Cli -- <command>
```

## Layout

```
code/src/ActionTrack.Core/    parsing, dates, people, items, storage. No console, no Gmail.
code/src/ActionTrack.Gmail/   the only project that references the MCP SDK
code/src/ActionTrack.Cli/     System.CommandLine commands and wiring
code/tests/ActionTrack.Tests/ xUnit. Fixtures/ holds the 36 sample notes and a test roster.
```

Dependency direction: Cli -> Gmail -> Core. Core never references the other two.
Core is organised by area (`Dates`, `People`, `Notes`, `Items`, `Storage`, `Ingest`), one folder per concept, namespace `ActionTrack.Core.<Area>`.

## Code conventions (these match the code that exists)

**Shape**
- `sealed` classes and records by default. Records for values. Static classes for pure functions (`DueDateResolver`, `LineScanner`). Primary constructors for injected dependencies (`PersonResolver(Roster roster)`).
- One public type per file, named after the file. Small records that only exist together may share a file (`ScannedLines.cs`).
- Regexes are `[GeneratedRegex]` on `partial` classes, named for what they match (`FirstNameAndInitial`), never inline `new Regex`.
- Nullable reference types on. A `?` in a signature means the caller must handle absence.

**Naming**
- Say what a thing is: `meetingDate`, `ownerText`, `commentStaysOpen`. No `data`, `info`, `tmp`, `flag`, no abbreviations.
- Methods are verb phrases (`ResolveWeekday`, `MatchByInitial`). Booleans read as assertions (`insideComment`, `IsTableDataRow`).
- No magic values: name every limit, key and keyword (`MidMonthDay`, `FrontMatterFence`).

**Methods**
- One job each. If the summary needs "and", split it.
- Doc comment on every public member another file calls, 30 words maximum, saying the one thing the signature cannot (what null means, what is ignored, which requirement it implements). Comments explain why, never what.
- Guard clauses first. No catch-and-continue unless the requirement says so (`REQ-ING-3`).

**Errors**
- Expected bad input is a value, not an exception: `NoteReadResult(Text, SkipReason)`, `NoteMetadataResult(Metadata, Problem)`, `OwnerResolution`. Messages name the file, the field and the value.
- Exceptions are for broken setup (`RosterException`) and are turned into exit codes only in the Cli project.

**Do not**
- Add an interface with one implementation and no test double. (`IDraftClient` and `IClock` exist because tests and `--dry-run` need a second implementation.)
- Add options, layers or DTOs nobody asked for.
- Narrow what is stored without saying so. Never silently drop an item or line: report it in the ingest summary.
- Use `double` for anything that is not a plain ratio. Dates are `DateOnly`, never strings.

## Tests

- xUnit, in `code/tests/ActionTrack.Tests/<Area>/`, mirroring `src`.
- Test names are sentences that state the behaviour: `A_quoted_checkbox_is_not_an_item_AC_ING_4a`.
- Expected values come from the notes or a calendar, worked out by hand, never copied from program output.
- Use the real sample files in `Fixtures/notes` through `TestPaths`. Temp files are deleted in `finally`.
- Test the rule the code exists for. For Gmail, that is: only `create_draft` is ever called.

## Safety rule: the tool never sends email

- `IDraftClient` has one method, `CreateDraftAsync`. Do not add a send method to it.
- The Gmail adapter calls MCP tools through `ToolAllowlist`, which holds only `create_draft`.
- Credentials come from environment variables. Never write them to a file in the repo, never log them.
- Any change near this code needs a test showing a send tool name is refused.

## Writing (docs, CLI output, error messages, commit messages)

Plain and specific. No filler openers ("Certainly", "Great question"), no stock words (leverage, robust, seamless, crucial), no "not X but Y" framing, no summary that repeats the text above it. Use real numbers, file names and examples. CLI output is short lines a person can scan: counts, ids, reasons. This tool has no UI beyond the terminal, so the UI rules do not apply.

## Before saying something works

Run `dotnet build` and `dotnet test`, read the output, and report what ran: "123 passed, 0 failed", not "tests pass". Say what was not verified (for example, anything that needs the real Gmail connection).
