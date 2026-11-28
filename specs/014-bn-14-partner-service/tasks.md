# Tasks: BN-14 MetroBiz Advisor Partner Page

**Feature**: BN-14 — MetroBiz Advisor partner page
**Spec**: [spec.md](spec.md)
**Plan**: [plan.md](plan.md)

## Execution Rules

- Complete tasks in order.
- Write and run each test before implementing the production behavior it verifies.
- Reuse the existing `tests/IS7024_GroupProject.Tests/GoogleBooks/FakeHttpMessageHandler.cs` pattern.
- Use only the requested MetroBiz fixtures; do not add setup or infrastructure tasks.
- Do not change `.specify/memory/constitution.md`.

## Ordered Tasks

- [ ] T001 [AC1] Add `tests/IS7024_GroupProject.Tests/Fixtures/metrobiz-history.json`, `metrobiz-empty.json`, and `metrobiz-invalid.json`, then add failing MetroBiz service tests in `tests/IS7024_GroupProject.Tests/MetroBiz/MetroBizServiceTests.cs` for a successful two-analysis response: assert `Success`, both analyses, the exact response order, and mapping of all seven fields (`neighborhood`, `businessType`, `reportedCrimes`, `buildingPermits`, `safetyScore`, `growthScore`, and `overallScore`).
- [ ] T002 [AC1] Add a failing MetroBiz service test using a response with one missing numeric value; assert only that the corresponding nullable DTO property maps to `null`. Display formatting is covered by T006 and must not be asserted in this service test.
- [ ] T003 [AC2] Add a failing MetroBiz service test using `metrobiz-empty.json` containing `[]`; assert `Empty` and `PartnerAnalysesResult.NoAnalysesMessage` equal to `No analyses available from MetroBiz Advisor yet.`.
- [ ] T004 [AC3] Add failing MetroBiz service tests using the existing `FakeHttpMessageHandler` pattern for HTTP 500, `TaskCanceledException` timeout, and invalid JSON from `metrobiz-invalid.json`; assert each returns `Unavailable` and `PartnerAnalysesResult.UnavailableMessage` equals `The partner service isn't available right now.` without throwing.
- [ ] T005 [AC1] Add a failing MetroBiz service test that inspects the recorded request and asserts exactly one `GET` request targets relative path `api/history`; assert no request uses `POST` or another write method.
- [ ] T006 [AC1] Add failing page-model tests in `tests/IS7024_GroupProject.Tests/MetroBiz/PartnerPageModelTests.cs` for public static helpers in `Pages/Partner.cshtml.cs`: `FormatScore(48.5m)` returns `"48.5"`, `FormatScore(87m)` returns `"87.0"`, `FormatScore(null)` returns `"—"`, `FormatCount(412)` returns `"412"`, and `FormatCount(null)` returns `"—"`; also assert that the page model exposes analyses in the same order returned by the service and that `Pages/Partner.cshtml` contains exactly seven `<th scope="col">` headers named Neighborhood, Business type, Reported crimes, Building permits, Safety score, Growth score, and Overall score.
- [ ] T007 [AC2][AC3] Add failing Partner page-model tests in `tests/IS7024_GroupProject.Tests/MetroBiz/PartnerPageModelTests.cs` that supply `Empty` and `Unavailable` service results and assert the page exposes the exact corresponding user messages without throwing.
- [ ] T008 [AC3] Add a failing Partner page-model test that makes `OnGetAsync` receive an `Unavailable` result and another fake service that throws an unexpected exception; assert both return a `PageResult`, do not throw, and set the message to `The partner service isn't available right now.`.
- [ ] T009 [AC1][FR-012] Add a failing Partner page-model access test in `tests/IS7024_GroupProject.Tests/MetroBiz/PartnerPageModelTests.cs` that uses reflection to assert `PartnerModel` has no `[Authorize]` attribute, sets an unauthenticated `HttpContext` with an anonymous `ClaimsPrincipal`, invokes `OnGetAsync`, and asserts it returns a `PageResult` with the analyses.
- [ ] T010 [AC4] Add a failing static layout/navigation contract test in `tests/IS7024_GroupProject.Tests/MetroBiz/PartnerNavigationTests.cs` that verifies `Pages/Shared/_Layout.cshtml` contains one `Partner` link targeting `/Partner` and follows the existing active/`aria-current` pattern. This static markup check is intentional and follows the existing `ReadingListPageTests` contract-test approach; no existing tests assert on navbar links.
- [ ] T011 [AC1][AC2][AC3] Implement `Services/MetroBiz/MetroBizOptions.cs`, `MetroBizAnalysisDto.cs`, `PartnerAnalysesResult.cs`, `IMetroBizService.cs`, and `MetroBizService.cs` so the tests pass: use the typed HttpClient GET, preserve returned order without filtering/ranking/deduplication, ignore unknown JSON fields, keep numeric fields nullable, log warnings, and convert non-success responses, `HttpRequestException`, timeout `TaskCanceledException`, and `JsonException` to `Unavailable` without throwing to the page.
- [ ] T012 [AC1][AC2][AC3][AC4][FR-012] Implement `Pages/Partner.cshtml.cs` and `Pages/Partner.cshtml`, including public static `FormatScore(decimal? value)` and `FormatCount(int? value)` helpers using `CultureInfo.InvariantCulture`, exact null fallbacks, ordered analysis exposure, exception-to-Unavailable handling in `OnGetAsync`, no authorization restriction, all seven headers/cells, required formatting, credit, and exact Empty/Unavailable messages.
- [ ] T013 [AC1][AC2][AC3][AC4] Update `Program.cs`, `appsettings.json`, and `Pages/Shared/_Layout.cshtml`: add the `MetroBiz:BaseUrl` section with the specified endpoint, register the typed client with a five-second timeout, and add the single Partner nav link using the existing active/`aria-current` pattern.
- [ ] T014 [AC1][AC2][AC3][AC4] Run `dotnet test` for the full solution, run `dotnet build IS7024_GroupProject.slnx`, and complete the manual checks in `quickstart.md`: Postman `GET /api/history`, run the app and open `/Partner`, verify the table/order/formatting/messages/nav link, and test a wrong `MetroBiz:BaseUrl` for the unavailable message; restore configuration afterward.

## Dependencies and Execution Order

- T001–T010 are test-first tasks and must be written and run before T011–T013 production implementation.
- T001–T005 cover the service contract and must complete before T011.
- T006–T010 cover page, formatting, exception, access, and navigation behavior and must complete before T012–T013.
- T011 implements the service required by T012.
- T012 implements the page behavior tested by T006–T009.
- T013 integrates configuration and navigation tested by T010.
- T014 depends on all prior tasks and runs the full build and test suite.
- No setup or infrastructure phase is required.

## Acceptance-Criterion Coverage

| Acceptance criterion | Tasks | Automated coverage |
|---|---|---|
| AC1 — Display all seven fields in partner response order | T001, T002, T005, T006, T009, T011, T012, T013, T014 | T001 mapping/order, T002 nullable mapping, T005 GET-only, T006 formatting/order/header tests, T009 unauthenticated page access |
| AC2 — Empty response message | T003, T007, T011, T012, T014 | T003 service result and T007 page-model message test |
| AC3 — Unavailable response message without error page | T004, T007, T008, T011, T012, T014 | T004 HTTP 500/timeout/invalid JSON and T007/T008 page-model message/no-throw tests |
| AC4 — Partner navbar link | T010, T013, T014 | T010 intentional static layout contract test |

## MVP Scope

- T001–T005 establish the service contract and failure behavior.
- T006–T010 establish page formatting, state, exception, access, and navigation acceptance coverage.
- T011–T013 implement the standalone Partner feature.
- T014 is required for final full-suite, solution build, and manual validation.
