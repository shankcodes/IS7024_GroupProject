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
- [ ] T002 [AC1] Add a failing MetroBiz service test using a response with one missing numeric value; assert that the corresponding nullable DTO property is `null` and that the Partner display contract represents the missing value as `—`.
- [ ] T003 [AC2] Add a failing MetroBiz service test using `metrobiz-empty.json` containing `[]`; assert `Empty` and `PartnerAnalysesResult.NoAnalysesMessage` equal to `No analyses available from MetroBiz Advisor yet.`.
- [ ] T004 [AC3] Add failing MetroBiz service tests using the existing `FakeHttpMessageHandler` pattern for HTTP 500, `TaskCanceledException` timeout, and invalid JSON from `metrobiz-invalid.json`; assert each returns `Unavailable` and `PartnerAnalysesResult.UnavailableMessage` equals `The partner service isn't available right now.` without throwing.
- [ ] T005 [AC1] Add a failing MetroBiz service test that inspects the recorded request and asserts exactly one `GET` request targets relative path `api/history`; assert no request uses `POST` or another write method.
- [ ] T006 [AC2][AC3] Add failing Partner page-model tests in `tests/IS7024_GroupProject.Tests/MetroBiz/PartnerPageModelTests.cs` that supply `Empty` and `Unavailable` service results and assert the page exposes the exact corresponding user messages without throwing.
- [ ] T007 [AC4] Add a failing layout/navigation test in `tests/IS7024_GroupProject.Tests/MetroBiz/PartnerNavigationTests.cs` that verifies `Pages/Shared/_Layout.cshtml` contains one `Partner` link targeting `/Partner` and follows the existing active/`aria-current` navigation pattern.
- [ ] T008 [AC1][AC2][AC3] Implement `Services/MetroBiz/MetroBizOptions.cs`, `MetroBizAnalysisDto.cs`, `PartnerAnalysesResult.cs`, `IMetroBizService.cs`, and `MetroBizService.cs` so the tests pass: use the typed HttpClient GET, preserve returned order without filtering/ranking/deduplication, ignore unknown JSON fields, keep numeric fields nullable, log warnings, and convert non-success responses, `HttpRequestException`, timeout `TaskCanceledException`, and `JsonException` to `Unavailable` without throwing to the page.
- [ ] T009 [AC1][AC2][AC3][AC4] Implement `Pages/Partner.cshtml.cs` and `Pages/Partner.cshtml`, then update `Program.cs`, `appsettings.json`, and `Pages/Shared/_Layout.cshtml`: register `MetroBiz:BaseUrl` with a five-second typed-client timeout; load results in `OnGetAsync`; render all seven fields in returned order with a `<caption>`, `<th scope="col">` headers, one-decimal scores, whole-number counts, `—` for missing values, the required credit, exact Empty/Unavailable messages, public signed-in/signed-out access, and one Partner nav link to `/Partner`.
- [ ] T010 [AC1][AC2][AC3][AC4] Run `dotnet test tests/IS7024_GroupProject.Tests/IS7024_GroupProject.Tests.csproj`, run `dotnet build`, and complete the manual checks in `quickstart.md`: Postman `GET /api/history`, run the app and open `/Partner`, verify the table/order/formatting/messages/nav link, and test a wrong `MetroBiz:BaseUrl` for the unavailable message; restore configuration afterward.

## Dependencies and Execution Order

- T001–T007 are test-first tasks and must be written and run before T008 or T009 production implementation.
- T001–T005 cover the service contract and must complete before T008.
- T006–T007 cover page/navigation behavior and must complete before T009.
- T008 implements the service required by T009.
- T009 integrates the service, page, configuration, and navigation.
- T010 depends on all prior tasks.
- No setup or infrastructure phase is required.

## Acceptance-Criterion Coverage

| Acceptance criterion | Tasks | Automated coverage |
|---|---|---|
| AC1 — Display all seven fields in partner response order | T001, T002, T005, T008, T009, T010 | T001 mapping/order test, T002 missing-value test, T005 GET-only test |
| AC2 — Empty response message | T003, T006, T009, T010 | T003 service result test and T006 page-model message test |
| AC3 — Unavailable response message without error page | T004, T006, T008, T009, T010 | T004 HTTP 500/timeout/invalid-JSON tests and T006 page-model message test |
| AC4 — Partner navbar link | T007, T009, T010 | T007 layout/navigation test |

## MVP Scope

- T001–T005 establish the service contract and failure behavior.
- T006–T007 establish page-state and navigation acceptance coverage.
- T008–T009 implement the standalone Partner feature.
- T010 is required for final automated and manual validation.
