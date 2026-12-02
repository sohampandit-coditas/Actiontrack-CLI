# actiontrack: Test specification

Status: living document. Update it in the same change as any test.
Last verified: `dotnet test` from `code/` on 2026-12-02: **239 passed, 0 failed** (166 test methods; table rows count as separate cases). Run three times in a row with the same result.

This file ties every requirement and acceptance criterion (AC) in `01-requirements.md` to the test that proves it. A requirement with no passing test is not done.

## 1. Rules for tests

1. Every test names the `AC-*` or `REQ-*` it proves, in the method name or the class summary.
2. Test names are sentences that state the behaviour, e.g. `A_quoted_checkbox_is_not_an_item_AC_ING_4a`.
3. Expected values are worked out by hand from the sample notes or a calendar. They are never pasted from program output.
4. Tests use the real sample files in `code/tests/ActionTrack.Tests/Fixtures/notes` through `TestPaths`. Edge cases that the sample does not contain are short inline strings.
5. Temp files and folders are removed in the same test (`finally` or `TempFolder`).
6. Pure logic is tested directly. Gmail is always a stand-in that records calls. No test contacts Gmail.
7. Tests that set `ACTIONTRACK_TODAY`, or run a command without `--today`, are in the `environment` collection, which runs alone. A race between two such tests was found and fixed on 2026-12-02.
8. A bug found later gets a test that fails first, then the fix.

## 2. Running

```powershell
cd code
dotnet test                                        # all tests
dotnet test --filter "FullyQualifiedName~Dates"    # one area
dotnet test --logger "console;verbosity=normal"    # see every case name
```

## 3. Fixtures and where expected numbers come from

| File | Content |
|------|---------|
| `Fixtures/notes/` | The 36 sample files, unchanged (35 `.md`, 1 `.txt`, 4 malformed) |
| `Fixtures/people.json` | Nine fake people with `@example.test` emails, including both Priyas and both Rahuls |

| Fact | How it was derived |
|------|--------------------|
| 4 notes are malformed: empty, binary, no date, unparseable date | Opening each file |
| 109 checkbox lines in the 31 valid notes | `grep` of `- [ ]`/`- [x]` lines (114) minus 4 in skipped notes, minus 1 inside the code fence |
| 6 lines not parsed (`*`/`+` bullets, table row, `ACTION:`) | Reading the offsite and finance notes |
| 6 items with no owner, 2 compound-owner items, 1 line without " to " | Reading the sample |
| 87 items after merging, 31 with an ambiguous owner | An independent Python re-implementation of the same rules, run once and compared with the program. The script is not stored in the repo. |

## 4. Test files

| File | Methods | Covers |
|------|---------|--------|
| `Dates/DueDateResolverTests.cs` | 2 | REQ-DATE resolution table (28 rows) |
| `Dates/DuePhraseExtractorTests.cs` | 4 | REQ-DATE extraction |
| `People/RosterTests.cs` | 5 | REQ-PPL-1 |
| `People/PersonResolverTests.cs` | 7 | REQ-PPL-2 |
| `Notes/NoteReaderAndMetadataTests.cs` | 10 | REQ-ING-2 |
| `Notes/LineScannerTests.cs` | 9 | REQ-ING-4 |
| `Items/ItemLineParserTests.cs` | 9 | REQ-ING-5, O2 |
| `Items/ItemKeyAndIdTests.cs` | 7 | REQ-DUP-1, REQ-STO-2 |
| `Items/ItemMergerTests.cs` | 10 | REQ-DUP-1, REQ-DUP-2, REQ-ING-6 |
| `Items/StatusCalculatorTests.cs` | 6 | REQ-LST-2 |
| `Items/ItemQueryTests.cs` | 8 | REQ-LST-1, REQ-LST-3 |
| `Items/ItemCompletionTests.cs` | 5 | REQ-DON-1..3 |
| `Storage/DataStoreTests.cs` | 6 | REQ-STO-1 |
| `Ingest/IngestServiceTests.cs` | 15 | REQ-ING-1..8, REQ-STO-3, REQ-NFR-3, REQ-NFR-5 on the 36 sample files |
| `Ingest/IngestReportWriterTests.cs` | 4 | REQ-ING-8 |
| `Followup/EmailComposerTests.cs` | 6 | REQ-FUP-3 |
| `Followup/FollowupServiceTests.cs` | 7 | REQ-FUP-1, 2, 6, 7 |
| `Gmail/GmailSafetyTests.cs` | 10 | REQ-FUP-4 |
| `Cli/IngestCommandTests.cs` | 6 | REQ-ING-3, 8, NFR-2 |
| `Cli/ListCommandTests.cs` | 8 | REQ-LST-1..3 |
| `Cli/DoneCommandTests.cs` | 7 | REQ-DON-1..3 |
| `Cli/FollowupCommandTests.cs` | 7 | REQ-FUP-1, 2, 5, 6, 7 |
| `Cli/CliEndToEndTests.cs` | 7 | REQ-NFR-1, 2, 4, 5 |
| `FixtureTests.cs` | 1 | Fixture folder holds 36 files |

Helpers: `TestPaths.cs`, `TempFolder.cs`, `EnvironmentCollection.cs`, `Cli/CliRunner.cs`, `Followup/RecordingDraftClient.cs`, `Items/TestItems.cs`.

## 5. Traceability: requirement and AC to test (all passing)

### Ingest

| AC | Test |
|----|------|
| ING-1a `.txt` ignored, not malformed | `IngestServiceTests.The_txt_file_is_ignored_not_reported_as_malformed_AC_ING_1a` |
| ING-2a..2f | `NoteReaderAndMetadataTests`: `An_empty_file_is_skipped_AC_ING_2a`, `A_binary_file_is_skipped_AC_ING_2b`, `A_note_with_no_date_is_malformed_AC_ING_2c`, `A_date_that_is_not_a_date_is_malformed_and_the_reason_quotes_it_AC_ING_2d`, `A_note_without_attendees_is_valid_AC_ING_2e`, `Plain_long_form_and_front_matter_dates_all_parse_AC_ING_2f` (plus attendee, whitespace-only and non-UTF-8 cases) |
| ING-3a run completes, 4 skipped with reasons | `IngestServiceTests.Four_malformed_notes_are_skipped_with_reasons_and_the_run_completes_AC_ING_3a`; `IngestCommandTests.Ingest_of_the_sample_folder_succeeds_and_prints_the_summary_AC_ING_3a_and_ING_8` |
| ING-4a..4d | `LineScannerTests` (`..._AC_ING_4a` to `..._AC_ING_4d`, plus unclosed fence, multi-line comment, `[X]`, table header, line numbers); on real notes `IngestServiceTests.The_quoted_refund_line_adds_no_second_mention_AC_ING_4a`, `The_nested_offsite_item_is_stored_AC_ING_4c`, `Six_lines_are_reported_as_not_parsed_AC_ING_4d` |
| ING-5a, 5b | `ItemLineParserTests.Placeholder_owner_words_mean_no_owner_AC_ING_5a`, `A_line_without_to_has_no_owner_keeps_its_whole_text_and_is_flagged_AC_ING_5b`; `IngestServiceTests.The_at_anita_line_is_reported_as_owner_not_parsed_AC_ING_5b` |
| ING-6a..6d | `ItemMergerTests` (`..._AC_ING_6a` to `..._AC_ING_6d`); on real notes `IngestServiceTests.Staging_setup_ticked_in_a_later_note_is_one_done_item_AC_ING_6a`, `A_line_ticked_only_once_is_stored_as_done_AC_ING_6b` |
| ING-7a done survives re-ingest | `IngestServiceTests.A_done_mark_from_the_done_command_survives_the_next_ingest_AC_ING_7a`; `DoneCommandTests.A_done_mark_survives_ingesting_again_AC_ING_7a` |
| ING-8 summary | `IngestReportWriterTests` (4), `IngestCommandTests` summary lines |

### People, dates, duplicates, storage

| AC | Test |
|----|------|
| PPL-1a | `PersonResolverTests.A_one_word_roster_name_resolves_by_its_first_name`; `RosterTests` (5) |
| PPL-2a, 2b | `PersonResolverTests.First_name_with_initial_or_full_name_picks_one_person`, `Bare_first_name_shared_by_two_people_is_ambiguous` |
| PPL-2c | counts in `IngestServiceTests.Lines_found_items_and_owner_groups_match_the_independently_checked_totals`; label in `ListCommandTests.Items_with_no_owner_and_no_due_date_appear_with_a_dash_AC_LST_3` |
| DATE-1..4 | `DueDateResolverTests.Phrase_resolves_to_the_calendar_date`, `Unrecognised_or_impossible_phrase_gives_no_date` |
| DATE-5 | `DuePhraseExtractorTests.Task_without_a_due_phrase_is_returned_whole_with_no_date`; `ItemLineParserTests.A_line_with_no_due_phrase_has_no_due_date_and_is_not_an_error` |
| DATE-6 | `DuePhraseExtractorTests.Due_phrase_is_removed_from_the_task_and_resolved`; `DataStoreTests.Dates_and_enums_are_stored_as_readable_text_AC_DATE_6` |
| DUP-1a | `ItemKeyAndIdTests.A_resolved_Priya_and_an_ambiguous_Priya_are_different_items_AC_DUP_1a`; `ItemMergerTests.A_resolved_Priya_and_a_bare_Priya_stay_separate_items_AC_DUP_1a` |
| DUP-1b, 1c | `ItemMergerTests.The_same_line_in_two_meetings_is_one_item_with_two_sources_AC_DUP_1b`, `A_later_mention_with_a_date_gives_the_item_its_due_date_AC_DUP_1c_and_2a` |
| DUP-2a | same as 1c; `IngestServiceTests.Cloud_budget_repeated_three_times_..._AC_DUP_2a`; `ItemMergerTests.A_later_mention_without_a_date_does_not_clear_an_earlier_date` |
| STO-1 | `DataStoreTests` (round trip, sorted ids, temp file, damaged file) |
| STO-2a | `ItemKeyAndIdTests.Ids_look_like_AT_dash_six_hex_characters_and_repeat_AC_STO_2a` and the collision tests |
| STO-3 | `IngestServiceTests.Items_whose_notes_are_gone_are_kept_unchanged_REQ_STO_3` |

### list, done, follow-up

| AC | Test |
|----|------|
| LST-1 order, LST-2 status | `ItemQueryTests.No_filter_returns_everything_sorted_...`; `StatusCalculatorTests` (6); `ListCommandTests.An_item_due_today_is_open_and_the_next_day_it_is_overdue_AC_LST_1`, `Moving_today_changes_what_is_shown_but_never_changes_the_stored_file_AC_LST_2` |
| LST-3, AC-LST-3, AC-LST-4 | `ItemQueryTests` (owner, status, due-before, combined), `ListCommandTests.Items_with_no_owner_and_no_due_date_appear_with_a_dash_AC_LST_3`, `Combined_filters_return_only_rows_matching_all_three_AC_LST_4`, `An_invalid_status_or_date_is_a_usage_error_with_exit_code_2` |
| DON-1..3 | `ItemCompletionTests` (5); `DoneCommandTests` (7) |
| FUP-1, 2, AC-FUP-2a | `FollowupServiceTests.One_draft_per_person_...REQ_FUP_1`, `Items_of_an_ambiguous_Priya_get_no_email_and_are_reported_AC_FUP_2a`, `Unknown_and_no_owner_items_...`, `A_person_with_no_email_...`; `FollowupCommandTests.Ambiguous_owners_are_listed_as_needing_resolution_and_get_no_email_AC_FUP_2a` |
| FUP-3 | `EmailComposerTests` (6), including exact text from `02-design.md` section 7 |
| FUP-4, AC-FUP-4a, 4b | `GmailSafetyTests`: allowlist holds only `create_draft`; 10 other tool names refused before reaching the server; full run calls only `create_draft` once per owner; `IDraftClient` has one method; no public member named like a send |
| FUP-5 | `FollowupCommandTests.Dry_run_prints_the_emails_and_never_asks_for_a_Gmail_connection_REQ_FUP_5` |
| FUP-6 | `FollowupServiceTests.One_failed_draft_is_reported_and_the_others_still_go_through_REQ_FUP_6`; `FollowupCommandTests.One_failed_draft_gives_exit_code_1_...` |
| FUP-7 | `FollowupCommandTests.A_real_run_saves_one_draft_per_resolved_owner_with_open_items_REQ_FUP_1_and_7` |

### Cross-cutting

| Requirement | Test |
|-------------|------|
| NFR-1 dates as yyyy-mm-dd | `CliEndToEndTests.Every_date_printed_by_list_is_in_year_month_day_form_REQ_NFR_1` |
| NFR-2 exit codes 0/1/2 | `CliEndToEndTests.Running_with_no_command_is_a_usage_error_REQ_NFR_2`, `IngestCommandTests`, `ListCommandTests`, `DoneCommandTests` |
| NFR-3 notes never written | `IngestServiceTests.Running_ingest_never_changes_the_notes_folder_REQ_NFR_3` |
| NFR-4 never crashes on the sample | `CliEndToEndTests.All_four_commands_run_in_order_on_the_sample_folder_without_failing_REQ_NFR_4` |
| NFR-5 deterministic | `IngestServiceTests.Ingesting_twice_gives_the_same_stored_file_REQ_NFR_5`, `CliEndToEndTests.The_same_data_and_today_give_identical_list_and_followup_output_REQ_NFR_5` |

## 6. Known gaps

- **Not verified against a real Gmail account.** The stand-in sits at the tool-call boundary, not a real MCP protocol server. A throwaway program confirmed the SDK can connect to Google's server and list its 30 tools (including `send_message`, `reply`, `forward`), but the sign-in and a real `create_draft` call need a Google OAuth client and a person at the keyboard. This is the one manual check left.
- The independent cross-check of 87 items and 31 ambiguous owners was run once and is not stored in the repo.
- `ItemsDone` in the ingest summary has no independently checked value, so tests assert named items, not the total.
- A failed Gmail sign-in is cached per run, so it fails fast for every owner. That behaviour is in `GmailDraftClient` and is not unit-tested, because it needs the real SDK client.
