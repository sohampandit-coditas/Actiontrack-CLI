# actiontrack: Requirements Specification

Status: DRAFT v2 (completion rules updated: `[x]` lines now create done items), awaiting approval. No design, plan or code exists yet.
Stage gate: Requirements (this file) -> Design -> Task plan -> Implementation + tests.
Each later artifact must cite the REQ and AC ids below.

## 1. Purpose

`actiontrack` is a C#/.NET command-line tool. It reads meeting notes written as markdown, keeps one record per action item, and drafts follow-up emails (never sends them).

## 2. Decisions already made by the product owner

| Id | Decision |
|----|----------|
| D1 | Language: C# / .NET. |
| D2 | Drafts are created by the CLI itself, calling the Gmail MCP server (`https://gmailmcp.googleapis.com/mcp/v1`) through the C# MCP SDK. |
| D3 | Recipient emails come from a roster file. Roster entries may have a first name only. |
| D4 | Only checkbox lines of the form `- [ ] ...` (not completed) and `- [x]` / `- [X]` (completed) create items. `*` and `+` bullets, tables and `ACTION:` lines do not. Quoted lines, code fences and HTML comments are ignored. |
| D5 | `[ ]` means not completed, `[x]`/`[X]` means completed. A completed line creates an item stored as done if none matches, and marks the matching item done if one exists. |
| D6 | A bare first name (e.g. "Priya") is ambiguous whenever the roster holds two people with that first name. No guessing from attendee lists. |
| D7 | Due dates resolve with the rule set in REQ-DATE. |
| D8 | Duplicates merge on owner + normalised task text. |
| D9 | Storage is a single JSON file. |
| D10 | A `--today <yyyy-mm-dd>` option (and `ACTIONTRACK_TODAY` env var) overrides the current date. |

## 3. Requirements

Wording: "shall" means mandatory. Each requirement has acceptance criteria (AC) that a test must be able to check.

### 3.1 Ingest

**REQ-ING-1: Scope.** `actiontrack ingest [folder]` reads every `*.md` file in the folder (default `./notes`, not recursive). Other file types are ignored and counted as "ignored".
- AC-ING-1a: `2026-09-19-offsite-draft.txt` is never parsed and is not reported as malformed.

**REQ-ING-2: Note validity.** A note is valid if it is readable text and has a parseable meeting date. Date sources, in order: `Date:` line, YAML front matter `date:`. Accepted formats: `2026-09-01`, `9 September 2026`, `Monday, 14 September 2026`. Attendees are read when present (`Attendees:` line or front matter list) but are not required.
- AC-ING-2a: `2026-09-09-notes-final-v2.md` (empty) is skipped and reported.
- AC-ING-2b: `scratch.md` (binary content) is skipped and reported.
- AC-ING-2c: `untitled.md` (no date) is skipped and reported, and its two items are not stored.
- AC-ING-2d: `2026-10-03-sales-pipeline.md` (`Date: sometime last week`) is skipped and reported.
- AC-ING-2e: `2026-09-23-standup.md` (no attendees) is valid and its items are stored.
- AC-ING-2f: `Date: 9 September 2026`, `Date: Monday, 14 September 2026` and front-matter dates all parse.

**REQ-ING-3: Robustness.** A bad file never stops the run. Each skipped file is reported with file name and reason. Ingest exits 0 when it finished, even with skipped files.
- AC-ING-3a: With the sample folder, the run completes and lists 4 skipped files with reasons.

**REQ-ING-4: Item lines.** An item is a line matching `- [ ] <text>` (not completed) or `- [x] <text>` / `- [X] <text>` (completed). Leading whitespace is allowed, so nested items count. Ignored regions: blockquote lines (`>`), fenced code blocks, HTML comments.
- AC-ING-4a: The quoted `> - [ ] Karan to refund affected customers by Friday` in the incident review is not stored.
- AC-ING-4b: The line inside the fenced block and the line inside the HTML comment in `2026-10-09-security-review.md` are not stored.
- AC-ING-4c: The indented `  - [ ] Karan to validate targets...` in the offsite note is stored.
- AC-ING-4d: Lines starting `* [ ]` or `+ [ ]`, the table row and the `ACTION:` line are not stored. Ingest reports them as "checkbox-like or action-like lines not parsed", with file and line number.

**REQ-ING-5: Owner and task.** The text is split at the first " to ": left side is the owner, right side is the task. If there is no " to", the item has no owner and the whole text is the task. Owner words Everyone, Someone, Anyone, Team, TBD mean no owner.
- AC-ING-5a: `Everyone to review the prototype...` and `TBD to write the design-system changelog` are stored with no owner.
- AC-ING-5b: `@anita: audit colour contrast...` is stored with no owner (no " to"), and reported as "owner not parsed".

**REQ-ING-6: Completion.** `[ ]` = not completed, `[x]`/`[X]` = completed. Completed lines are parsed like any item (REQ-ING-5, REQ-DATE) and merged by REQ-DUP-1. Note-derived status of an item is the status in the most recent meeting that mentions it. A completed line with no matching item creates a new item with status done.
- AC-ING-6a: After ingest, "Rahul to set up the staging environment" (open on 09-01, `[x]` on 09-08) is one item, done, with two sources.
- AC-ING-6b: "Lena to update the Acme account notes" (`[x]` only, 2026-10-10) is stored as done and shows under `list --status done`.
- AC-ING-6c: If a later note shows `[ ]` for an item an earlier note showed `[x]`, the item is open, unless it was marked done with the `done` command.
- AC-ING-6d: "Karan to approve the Q4 cloud spend" (`[X]` on 10-02) is done and merges with the open 09-30 line.

**REQ-ING-7: Idempotent.** Running ingest twice on the same folder gives the same data file (apart from a timestamp). Items marked done with the `done` command stay done on every later ingest.
- AC-ING-7a: ingest, `done <id>`, ingest again: the item is still done.

**REQ-ING-8: Summary.** Ingest ends by printing: files scanned, valid, skipped (with reasons), ignored; items new, merged into existing, stored as done, owner ambiguous, no owner, no due date; lines not parsed.

### 3.2 People and names

**REQ-PPL-1: Roster.** Roster file `people.json` (path via `--roster`, default next to the data file): a list of `{ "name": "...", "email": "..." }`. `name` may be one word.
- AC-PPL-1a: Roster with `{"name":"Meera","email":"m@x"}` resolves "Meera" to that person.

**REQ-PPL-2: Resolution.** An owner string resolves to a roster person as follows, first match wins:
1. Full name equals a roster name (case-insensitive).
2. First name + last initial ("Priya N.") equals exactly one roster person.
3. Bare first name equals exactly one roster first name.
4. Bare first name equals two or more roster people: ambiguous.
5. No roster match: unknown person, kept as written.
- AC-PPL-2a: With roster containing Priya Nair and Priya Shah, "Priya N." resolves to Priya Nair, "Priya S." to Priya Shah, and "Priya" is ambiguous, even in meetings where only one Priya attended.
- AC-PPL-2b: Same for Rahul Mehta and Rahul Verma.
- AC-PPL-2c: Ambiguous and unknown owners are shown as such in `list` and are counted in the ingest summary.

### 3.3 Dates

**REQ-DATE: Due-date resolution.** A due phrase is the text after " by ", " on ", " for ", " due " or " from " (with optional leading dash or comma). Resolve against the meeting date M:

| Phrase | Result |
|--------|--------|
| ISO date `2026-09-08` | that date |
| `10 Sep`, `Oct 3rd`, `2 Oct`, `Wed 16 Sep`, `Saturday 10 Oct` | that day and month, year of M |
| Weekday name or abbreviation (`Friday`, `Wed`) | first such weekday on or after M |
| `next <weekday>` | that weekday in the calendar week after M's week (weeks run Mon-Sun) |
| `tomorrow` | M + 1 day |
| `EOD`, `end of day` | M |
| `EOD tomorrow` | M + 1 day |
| `end of next week` | Friday of the week after M's week |
| `end of month` | last day of M's month |
| `mid-October` (any month) | the 15th of that month, year of M |
| anything else | no due date, and the item is listed under "due phrase not understood" |

- AC-DATE-1: 2026-09-01 (Tue) "by Friday" -> 2026-09-04; "by Thursday" -> 2026-09-03.
- AC-DATE-2: 2026-09-03 "by end of next week" -> 2026-09-11. 2026-09-14 "by Wed 16 Sep" -> 2026-09-16.
- AC-DATE-3: 2026-09-21 "by EOD tomorrow" -> 2026-09-22. 2026-10-05 "by next Tuesday" -> 2026-10-13.
- AC-DATE-4: 2026-09-30 "by 2 Oct", 2026-09-10 "by 2026-09-14" resolve as written. "by Oct 3rd" -> 2026-10-03.
- AC-DATE-5: An item with no due phrase has no due date and is not an error.
- AC-DATE-6: Stored due dates are real calendar dates (`yyyy-mm-dd`), never the original words. The original phrase is kept as a separate field for traceability.

### 3.4 Duplicates

**REQ-DUP-1: Key.** Two lines are the same item when owner (after resolution) and normalised task text are equal. Normalisation: lowercase, drop punctuation, drop the due phrase, drop the words "the", "a", "an".
- AC-DUP-1a: "Priya N. to send revised quote to Acme — by Friday" (09-08) and the `[x]` "Priya to send the revised quote to Acme" (09-15) are different items, because one owner resolves to Priya Nair and the other is ambiguous.
- AC-DUP-1b: "Anita to share updated wireframes by Thursday" on 09-15 and 09-22 become one item with two sources.
- AC-DUP-1c: "Sam to confirm cloud budget with finance" (09-01, no date) and the 09-15 version (by Friday) become one item.

**REQ-DUP-2: Merge.** A merged item keeps every source file. Its due date is the one from the most recent meeting that states a due date. A mention without a due date does not clear an earlier date.
- AC-DUP-2a: The merged cloud-budget item has due date 2026-09-18.

### 3.5 Storage and identity

**REQ-STO-1:** Items are stored in one JSON file (`--data`, default `./actiontrack.json`). Per item: id, owner (as written), resolved person or status (resolved / ambiguous / unknown / none), task, due date, due phrase, source files with meeting dates, status, how and when it was marked done.
**REQ-STO-2:** An item id is stable across ingests: derived from the dedupe key, short enough to type.
- AC-STO-2a: Two ingests give the same id for the same item.
**REQ-STO-3:** Items whose source note is later deleted stay in the data file.

### 3.6 list

**REQ-LST-1:** `actiontrack list` prints one row per item: id, status, owner, due date, task, source count/first source. Sorted by due date (no date last), then id.
**REQ-LST-2: Status, computed on every run from the current date (or `--today`):**
- done: marked done.
- overdue: not done and due date earlier than today.
- open: not done, and (no due date, or due date today or later).
These three are mutually exclusive.
**REQ-LST-3: Filters**, combinable with AND:
- `--owner <text>`: case-insensitive match on resolved full name or first name. "--owner Priya" returns both Priyas and ambiguous "Priya" items.
- `--status open|done|overdue`: invalid value is an error with a usage message.
- `--due-before <yyyy-mm-dd>`: due date strictly earlier. Items with no due date are excluded.
- AC-LST-1: With `--today 2026-09-20`, an item due 2026-09-18 and not done is overdue; due 2026-09-20 is open.
- AC-LST-2: Same data, `--today 2026-12-02`: nearly all undone items are overdue; no stored field changes between the two runs.
- AC-LST-3: Items with no owner and items with no due date appear in the output, with `-` in the empty column.
- AC-LST-4: `--status overdue --owner Karan --due-before 2026-10-01` returns only items satisfying all three.

### 3.7 done

**REQ-DON-1:** `actiontrack done <id>` marks the item done, records the time, exits 0.
**REQ-DON-2:** Unknown id: message, exit code 1, no change. Already done: message, exit code 0, no change.
**REQ-DON-3:** Ids are matched case-insensitively.

### 3.8 followup

**REQ-FUP-1: Selection.** One email per resolved owner who has at least one open or overdue item. Done items are not included.
**REQ-FUP-2: Not included, but reported on screen:** items with no owner, items with an ambiguous owner, owners missing from the roster or without an email.
- AC-FUP-2a: Bare "Priya" items produce no email and are listed as "needs owner resolution".
**REQ-FUP-3: Content.** Plain text, short. Subject names the owner's open and overdue counts. Body: greeting by first name, overdue items first (task, original due date, days overdue, meeting date), then open items (task, due date or "no due date"). No more than 1 line per item; sign-off with no invented sender name (sender is the Gmail account).
**REQ-FUP-4: Draft only.** The tool creates drafts using the Gmail MCP `create_draft` tool. It must not call any send, forward or reply-and-send tool. The code holds an allowlist of MCP tool names containing only `create_draft`.
- AC-FUP-4a: A test with a fake MCP server records every tool name called; the run only ever calls `create_draft`.
- AC-FUP-4b: There is no code path, flag or config that sends.
**REQ-FUP-5: Options.** `--owner <name>` limits to one person. `--dry-run` prints each email and the recipient without contacting Gmail.
**REQ-FUP-6: Failure.** If Gmail authentication or a draft call fails, the tool reports which owner failed, continues with the others, and exits 1.
**REQ-FUP-7: Output.** After running, print one line per owner: recipient, number of items, draft id or failure reason.

### 3.9 Cross-cutting

**REQ-NFR-1:** Dates in output use `yyyy-mm-dd`.
**REQ-NFR-2:** Exit codes: 0 success, 1 runtime error (unknown id, Gmail failure), 2 usage error (bad option).
**REQ-NFR-3:** The tool never writes to the notes folder.
**REQ-NFR-4:** The tool never crashes with an unhandled exception on any file in the sample folder.
**REQ-NFR-5:** Deterministic: given the same notes, roster, data file and `--today`, output is identical.

## 4. Out of scope

Sending email. Editing notes. Recursive folders. Parsing `*`/`+` bullets, tables, `ACTION:` lines. Guessing an owner from attendees. Fuzzy (non-exact) duplicate matching. A command to fix an ambiguous owner by hand. Any UI.

## 5. Known risk

The Gmail MCP endpoint needs OAuth and, for a third-party client, a Google Cloud OAuth client registered by you. I have not verified what that endpoint requires. The plan therefore starts with a spike that connects from a small C# program and calls `create_draft` once, before any other `followup` work. If the spike fails, REQ-FUP-4 stays but D2 needs to be revisited with you.

## 6. Sample-data traceability (ground truth for tests)

36 files in `notes.zip`: 35 `.md`, 1 `.txt`.

| File | Behaviour it exercises | Requirement |
|------|-----------------------|-------------|
| 2026-09-09-notes-final-v2.md | empty file | ING-2, ING-3 |
| scratch.md | binary content | ING-2, ING-3 |
| untitled.md | no header, no date | ING-2 |
| 2026-10-03-sales-pipeline.md | unparseable date | ING-2, DATE |
| 2026-09-19-offsite-draft.txt | not .md | ING-1 |
| 2026-09-23-standup.md | no attendees | ING-2 |
| 2026-09-09-qa-standup.md, 2026-09-14-onboarding-flow-design.md | alternative date formats | ING-2 |
| 2026-09-16-standup.md, 2026-09-30-standup.md | front-matter metadata | ING-2 |
| 2026-09-21-incident-review.md | quoted fake item | ING-4 |
| 2026-10-09-security-review.md | code fence, HTML comment | ING-4 |
| 2026-09-30-q4-offsite.md | nested item, `*` `+` bullets, table, `ACTION:`, "Everyone", ambiguous Priya/Rahul | ING-4, ING-5, PPL-2 |
| 2026-10-02-finance-sync.md | `[X]`, `*` and `+` bullets | ING-4, ING-6 |
| 2026-09-18-design-review.md | `@anita:`, "TBD", "Everyone", "Anita & Rahul", "Lena (with Priya)" | ING-5 |
| 2026-09-10-acme-renewal-prep.md | "Someone to" | ING-5 |
| quote-portal weekly series (09-01 to 10-13) | duplicates, changing dates, `[x]` | DUP, ING-6 |
| billing-migration series | Priya Nair / Priya Shah, Rahul Mehta / Rahul Verma | PPL-2 |

Exact expected item counts will be written into the test plan once the design is approved.

## 7. Traceability matrix (to be filled in at later stages)

| Requirement | Design section | Task | Code | Test |
|-------------|----------------|------|------|------|
| REQ-ING-1..8 | pending | pending | pending | pending |
| REQ-PPL-1..2 | pending | pending | pending | pending |
| REQ-DATE | pending | pending | pending | pending |
| REQ-DUP-1..2 | pending | pending | pending | pending |
| REQ-STO-1..3 | pending | pending | pending | pending |
| REQ-LST-1..3 | pending | pending | pending | pending |
| REQ-DON-1..3 | pending | pending | pending | pending |
| REQ-FUP-1..7 | pending | pending | pending | pending |
| REQ-NFR-1..5 | pending | pending | pending | pending |

## 8. Open points needing your decision

| Id | Question | My default |
|----|----------|------------|
| O1 | Is `open` exclusive of `overdue` in `list`? | Yes, exclusive (REQ-LST-2). |
| O2 | Compound owners ("Anita & Rahul", "Lena (with Priya)"): how to store? | Owner = unknown, as written; reported; excluded from emails. |
| O3 | Due phrases after "on", "for", "from" (e.g. "demo on 2026-10-14", "freeze from 9 Oct")? | Accepted as due dates (REQ-DATE). |
| O4 | Owner with no roster entry or no email: draft without a recipient, or skip? | Skip and report (REQ-FUP-2). |
| O5 | Running `followup` twice: second run creates duplicate drafts. Guard against it? | No guard; `--dry-run` exists for previews. |
| O6 | RESOLVED: `[X]` counts as completed; lone `[x]` lines create done items. Leading spaces before the bullet are still my default (allowed), so nested items parse. | Allowed. |
