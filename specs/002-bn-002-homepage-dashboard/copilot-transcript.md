# BN-02 Homepage Dashboard — Reconstructed Development History

> **Reconstruction notice:** This is a reconstructed development history based on repository evidence. It is not an original Copilot chat transcript. The repository does not provide a verified conversation log for this feature, and no conversations, commands, test executions, or timestamps are invented here.

## Feature identity and evidence scope

- Feature: BN-02 / BN-002 Homepage Dashboard
- Feature directory: `specs/002-bn-002-homepage-dashboard/`
- Spec branch recorded in the artifacts: `002-bn-002-homepage-dashboard`
- Recorded specification and plan date: `2026-11-16` (`spec.md`, lines 3–7; `plan.md`, lines 1–5)
- The specification is marked `Draft`, so the repository does not establish a formally approved/final status even though implementation artifacts and checked tasks exist.
- Primary evidence reviewed: `spec.md`, `plan.md`, `research.md`, `data-model.md`, `contracts/homepage.md`, `quickstart.md`, `checklists/requirements.md`, `tasks.md`, `Pages/Index.cshtml`, `Pages/Index.cshtml.cs`, `Services/ReadingListStore.cs`, `tests/IS7024_GroupProject.Tests/Pages/IndexModelTests.cs`, and related test notes.

## 1. `/speckit.specify`

The specification records the request to redesign the existing BookNest home page while preserving search. It defines four user stories:

1. Search for books from Home, including existing validation, empty-result, unavailable-service, signed-out, and cover-fallback behavior.
2. Review signed-in reading activity: Currently Reading and current-year recent completions.
3. Track the signed-in reader's annual goal using actual completed books.
4. Choose a saved Want to Read book from Read Next.

The acceptance criteria explicitly prohibit fabricated books, goals, dates, progress, covers, and ratings; require reader-specific data isolation; define signed-out prompts; and require responsive behavior. The requirements also state that the feature must preserve/link Add to List only if it already exists and must not add a new search algorithm or recommendation source (`spec.md`, lines 9–18, 39–73, 77–119).

The requirements checklist is fully checked and says that no clarification markers remain, acceptance scenarios and edge cases are defined, and the specification is ready for planning (`checklists/requirements.md`, lines 7–34).

## 2. `/speckit.clarify` (applicability)

No separate clarify artifact or clarification transcript is present for BN-02. The specification checklist records `[x] No [NEEDS CLARIFICATION] markers remain` and states that the requirements are testable and unambiguous (`checklists/requirements.md`, lines 14–23). Therefore, the evidence supports “clarification was not required or is not separately recorded,” not a reconstructed conversation.

## 3. `/speckit.plan`

The plan keeps the existing Razor Pages home/search surface and reuses the existing Google Books service, `ApplicationDbContext`, `ReadingList`, `ReadingGoal`, `Book`, and Identity data. It explicitly avoids new services, models, tables, migrations, dependencies, and Add to List functionality (`plan.md`, lines 7–29).

The planned implementation surface is:

- `Pages/Index.cshtml` for search and dashboard presentation.
- `Pages/Index.cshtml.cs` for existing search orchestration and user-scoped dashboard reads.
- `Pages/Shared/_Layout.cshtml` and `wwwroot/css/site.css` for navigation and responsive theme styling.
- Existing models/context/store and the xUnit test project (`plan.md`, lines 44–84).

The plan's constitution gate and post-design re-check are recorded as passing for maintainability, testing, UX, performance, .NET 10 Razor Pages, and user-data isolation (`plan.md`, lines 31–42). The research and data-model documents further record the decisions to use asynchronous user-scoped reads, current-year date boundaries, actual completion dates, saved Want to Read entries, signed-out isolation, and the existing placeholder cover behavior.

## 4. `/speckit.tasks`

`tasks.md` organizes the work into setup, four user-story phases, and polish. The task file marks T001–T033 and T036–T037 as complete. It specifies tests immediately after related implementation tasks and identifies the existing xUnit/SQLite infrastructure as sufficient (`tasks.md`, lines 1–21, 25–59, 63–108).

The planned task progression was:

- Preserve GET search binding, messages, result presentation, and cover fallback (T002–T009).
- Load and render only the authenticated reader's Reading and current-year Finished entries, excluding undated, other-year, and other-reader records (T010–T017).
- Load/save the current-year goal, calculate rounded/capped progress, and preserve the saved goal on invalid input (T018–T027).
- Load/render only the authenticated reader's Want to Read entries and independent empty states (T028–T031).
- Add signed-out prompts and isolation tests (T032–T033).
- Run automated tests and build (T036–T037).

Two tasks remain unchecked: T034, rendered Reading Goal verification using real test-reader data, and T035, browser verification at 320px, tablet, and desktop widths plus navigation checks (`tasks.md`, lines 99–108). This is an important distinction from the checked automated tasks.

## 5. `/speckit.analyze` (applicability)

No separate `analyze` report is present in the BN-02 feature directory. The plan contains a constitution check and post-design re-check, and the requirements checklist is complete, but these are not evidence of a separate `/speckit.analyze` execution. The reconstructed phase is therefore recorded as “not separately evidenced.”

## 6. `/speckit.implement`

The source reflects the planned implementation:

- `IndexModel` preserves GET `Query` binding, empty-query handling, and delegation to `IGoogleBooksService.SearchAsync` (`Pages/Index.cshtml.cs`, lines 22–24 and 86–107).
- Dashboard properties include `CurrentGoal`, `FinishedBookCount`, `CurrentlyReading`, `ReadNext`, `RecentlyFinished`, and month groupings (`Pages/Index.cshtml.cs`, lines 39–64).
- Goal saving is authenticated, current-year scoped, rejects values below one with `Goal must be at least 1 book.`, and creates/updates only the current reader's goal (`Pages/Index.cshtml.cs`, lines 109–143).
- Cover URLs are accepted only when they are well-formed absolute HTTP/HTTPS URLs; otherwise `/images/no-cover.svg` is used. Browser load failure disables the handler before switching to the placeholder (`Pages/Index.cshtml.cs`, lines 145–163).
- The home page renders the search surface, signed-out prompt, goal area, dashboard cards, and existing Add to List/sign-in paths (`Pages/Index.cshtml`, lines 13–83 and 86 onward).
- The implementation uses actual `Reading`, `WantToRead`, and dated current-year `Finished` entries, with user filtering and no personal reads for signed-out visitors (`Pages/Index.cshtml.cs`, lines 178–239).

The source-visible implementation therefore aligns with the plan's reuse and data-isolation boundaries. The presence of code and checked task items establishes implementation evidence, but does not establish the order or exact conversational steps in which the code was written.

## 7. Testing and acceptance-criteria verification

Automated evidence is present in `IndexModelTests.cs` and the feature quickstart:

- Title, author, genre-related, and review-related query forwarding is tested against the fake service, with assertions based on returned data (`IndexModelTests.cs`, lines 23–54).
- Empty query behavior verifies the exact existing message and that the service is not called (`IndexModelTests.cs`, lines 56–88).
- No-results and service-unavailable feedback are covered (`IndexModelTests.cs`, lines 103–123).
- Authenticated dashboard tests verify user scoping, Reading/WantToRead data, current-year completion filtering, month grouping, and goal values (`IndexModelTests.cs`, lines 125–200 and later goal tests).
- Cover tests verify invalid URL values render `/images/no-cover.svg` and valid images have the non-retrying `onerror` fallback (`IndexModelTests.cs`, lines 215–240).
- Goal tests cover halfway-up rounding, the 100% cap, invalid target preservation, and valid creation/update (`IndexModelTests.cs`, lines 242 onward).

`quickstart.md` records **43 tests passed, 0 failed, 0 skipped** and a successful web-application build as the documented validation result (`quickstart.md`, lines 10–26). This reconstruction treats those as repository-documented results, not as a new test execution by this review. The same file explicitly says that real-browser checks for the goal card and 320px/tablet/desktop layout were not performed and points to T034–T035 as remaining work (`quickstart.md`, lines 28–38).

The later unit-test notes also state that BN-7/homepage search, dashboard filtering, and reading-goal behavior are covered by `IndexModelTests` (`specs/013-unit-tests/demo-notes.md`, lines 3–9).

## 8. Bug fixes and refinements evidenced by the repository

The repository records several important refinements in requirements, tasks, source, and tests:

- Cover handling was tightened from merely displaying a URL to validating absolute HTTP/HTTPS URLs and adding a one-time browser fallback that cannot recurse on a failed placeholder.
- Dashboard queries were constrained to the authenticated user's ID and to current-year entries with actual completion dates; undated and out-of-year entries are excluded.
- Goal progress was defined as rounded, capped percentage while preserving the actual completion count and rejecting a target below one.
- Signed-out behavior was made explicit: search remains available, but personal dashboard data is not loaded or rendered.
- Add to List was preserved as an existing flow rather than reimplemented as part of the homepage redesign.
- Responsive and accessibility requirements were added to the task and contract documents, while the actual browser verification remains open.

These are repository-evidenced refinements. No commit-by-commit ordering is asserted.

## 9. Final implementation results

**Implemented according to source and checked tasks:** the homepage/search surface, user-scoped dashboard sections, current-year goal calculation/save behavior, signed-out prompts, cover fallback, responsive styling work, and automated test/build tasks.

**Documented validation:** the feature quickstart reports 43 passing tests and a successful build; the unit-test notes report coverage for search, dashboard filtering, and goal behavior.

**Outstanding verification:** T034 and T035 remain unchecked, and the quickstart explicitly says real-browser goal-card and responsive layout checks were not performed. The feature specification itself remains marked `Draft`.

**Git history evidence limitation:** Git commit history could not be verified in this review environment because the PowerShell `git` command was unavailable and repository `.git` metadata was not exposed through the available workspace file tools. No commit hashes, authors, commit messages, or commit timestamps are fabricated here.
