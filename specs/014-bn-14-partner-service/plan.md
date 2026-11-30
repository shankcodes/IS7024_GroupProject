# Implementation Plan: BN-14 MetroBiz Advisor Partner Page

**Branch**: `BN-14-Call-partner-team-service-and-show-its-data-on-Book-Details-sureshs8` | **Date**: 2026-11-16 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/014-bn-14-partner-service/spec.md`

## Summary

Add the smallest standalone `/Partner` Razor Page that reads and displays MetroBiz Advisor history. The typed service will map the partner response without filtering, ranking, or deduplication, and the page will render every analysis in returned order with explicit score, count, and missing-value formatting. Partner failures will become a friendly unavailable state without affecting existing BookNest pages.

## Technical Context

**Language/Version**: C# / .NET 10

**Framework**: ASP.NET Core Razor Pages

**Primary Dependencies**: Existing ASP.NET Core, typed `HttpClient`, `Microsoft.Extensions.Options`, `System.Net.Http.Json`, and xUnit

**Partner endpoint**: `GET https://metro-biz-advisor-is7024-e5gcbdfqhuaddggw.mexicocentral-01.azurewebsites.net/api/history`

**Authentication**: None; no API key or partner write operation

**Storage**: None; no database, migration, persistence, or cache

**Timeout**: Five seconds for the MetroBiz typed HttpClient

**Testing**: Existing `tests/IS7024_GroupProject.Tests` project, reusing the Google Books `FakeHttpMessageHandler` pattern and adding the requested JSON fixtures

**Constraints**: No new NuGet packages; no changes to Home, My List, or Book Details other than the shared Partner navigation link; no data-model or contracts artifacts

## Constitution Check

*GATE: Must pass before implementation. Re-check after implementation.*

- **Code quality and maintainability**: PASS — use focused MetroBiz options, DTO, result, interface, service, and one dedicated Razor Page following the existing project structure.
- **Testing standards**: PASS — use deterministic tests for successful mapping/order, nullable formatting, empty results, invalid JSON, non-success responses, timeouts, no partner writes, and navbar navigation.
- **Consistent user experience**: PASS — provide an accessible table with a caption and scoped headers, the required credit, exact Empty/Unavailable messages, and public access for signed-in and signed-out visitors.
- **Performance requirements**: PASS — use asynchronous HTTP, a five-second timeout, no retries, no caching, and no repeated work beyond one request per page load.
- **Technology and security constraints**: PASS — target .NET 10 Razor Pages, use only existing dependencies, send no API key, encode rendered partner values through Razor, and make no persistent changes.
- **Development workflow**: PASS when implementation is complete — run focused tests, the full suite, and the solution build without changing the constitution.

## Project Structure and File Scope

### New application files

- `Services/MetroBiz/MetroBizOptions.cs` — `SectionName = "MetroBiz"` and `BaseUrl`.
- `Services/MetroBiz/MetroBizAnalysisDto.cs` — nullable properties for all partner fields; unknown JSON fields ignored.
- `Services/MetroBiz/PartnerAnalysesResult.cs` — `Success`, `Empty`, and `Unavailable` statuses, analysis list, and constants:
  - `No analyses available from MetroBiz Advisor yet.`
  - `The partner service isn't available right now.`
- `Services/MetroBiz/IMetroBizService.cs` — abstraction for loading partner history.
- `Services/MetroBiz/MetroBizService.cs` — typed-client GET, ordered deserialization, warning logs, and failure conversion.
- `Pages/Partner.cshtml` — accessible table, empty/unavailable states, formatting through page-model helpers, and `Data from MetroBiz Advisor` credit.
- `Pages/Partner.cshtml.cs` — `OnGetAsync` result loading, page state, public `FormatScore`/`FormatCount` helpers, and exception-to-Unavailable handling.

### Modified application files

- `Program.cs` — configure `MetroBizOptions` and register the typed client with `BaseAddress` from `MetroBiz:BaseUrl` and a five-second timeout.
- `appsettings.json` — add:
  `"MetroBiz": { "BaseUrl": "https://metro-biz-advisor-is7024-e5gcbdfqhuaddggw.mexicocentral-01.azurewebsites.net/" }`
- `Pages/Shared/_Layout.cshtml` — add one `Partner` nav link using the existing link markup and active/`aria-current` pattern.

### New tests and fixtures

- `tests/IS7024_GroupProject.Tests/MetroBiz/MetroBizServiceTests.cs` — successful GET/order mapping, empty response, invalid JSON, non-success status, timeout, nullable fields, unknown fields, and no-write behavior.
- `tests/IS7024_GroupProject.Tests/MetroBiz/PartnerPageModelTests.cs` — Empty/Unavailable page states, formatting helper behavior, returned-order exposure, seven-header contract, and unexpected-exception handling.
- `tests/IS7024_GroupProject.Tests/MetroBiz/PartnerNavigationTests.cs` — intentional static `_Layout.cshtml` contract check following the existing `ReadingListPageTests` approach.
- `tests/IS7024_GroupProject.Tests/Fixtures/metrobiz-history.json` — valid multi-analysis response in newest-first order.
- `tests/IS7024_GroupProject.Tests/Fixtures/metrobiz-empty.json` — valid empty-list response.
- `tests/IS7024_GroupProject.Tests/Fixtures/metrobiz-invalid.json` — invalid JSON response.

## Implementation Sequence

1. Add the three MetroBiz fixtures and failing service tests for GET mapping, exact response order, nullable values, ignored unknown fields, empty response, invalid JSON, non-success status, timeout, and absence of write requests.
2. Add failing page-model tests for `FormatScore`, `FormatCount`, returned-order exposure, all seven table headers, and `—` missing-value behavior.
3. Add failing page-model tests for exact Empty/Unavailable messages and unexpected service exceptions returning `PageResult` without throwing.
4. Add the intentional static `_Layout.cshtml` navigation contract test using the existing `ReadingListPageTests` approach.
5. Implement `MetroBizOptions`, `MetroBizAnalysisDto`, `PartnerAnalysesResult`, `IMetroBizService`, and `MetroBizService` to satisfy the service tests. Use `GET api/history`, preserve returned order, ignore unknown JSON fields, log warnings, and convert all specified failures to `Unavailable` without throwing.
6. Implement `Pages/Partner.cshtml.cs` with `OnGetAsync`, public static `FormatScore(decimal?)` and `FormatCount(int?)` using `CultureInfo.InvariantCulture`, ordered analysis exposure, and unexpected-exception-to-Unavailable handling.
7. Implement `Pages/Partner.cshtml` with the required caption, seven `th scope="col"` headers, helper-based formatting for every numeric cell, partner credit, and exact Empty/Unavailable messages.
8. Update `Program.cs` and `appsettings.json` with the `MetroBiz:BaseUrl` section and five-second typed-client registration; add the single Partner link to `_Layout.cshtml` using the existing active/`aria-current` pattern.
9. Run the full xUnit test suite and `dotnet build`, then complete the Postman GET, `/Partner`, formatting/order/message/navigation, and wrong-BaseUrl checks from `quickstart.md`; restore configuration afterward.

## Explicitly Excluded

- No Home-page feature or recommendation card changes.
- No My List or Book Details changes.
- No filtering by business type, ranking, or neighborhood de-duplication.
- No POST, PUT, PATCH, DELETE, or other partner write request.
- No API key, authentication header, new NuGet package, database table, migration, persistence, or caching.
- No unrelated layout redesign; only the one required Partner link is added.
- No `data-model.md` or `contracts/` artifacts.
- No modification to `.specify/memory/constitution.md`.

## Post-Implementation Constitution Re-check

Confirm the final diff is limited to the listed service, page, configuration, layout, test, and fixture files; all partner failures are handled without page exceptions; accessibility and formatting requirements pass; no partner writes or persistence were added; and tests/build succeed without new warnings.
