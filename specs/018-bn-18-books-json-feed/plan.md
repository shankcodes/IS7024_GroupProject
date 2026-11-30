# Implementation Plan: BN-18 Books JSON Feed

**Branch**: `BN-18-Expose-a-read-only-JSON-feed-of-books-and-ratings-sureshs8` | **Date**: 2026-11-28 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/018-bn-18-books-json-feed/spec.md`

## Summary

Add the smallest ASP.NET Core minimal-API surface needed to expose public, read-only JSON for BookNest books and their reader/rating aggregates. Reuse the existing `ApplicationDbContext`, EF Core provider setup, and SQLite in-memory test pattern. Do not add pages, entities, migrations, packages, persistence, caching, or write endpoints.

## Technical Context

**Language/Version**: C# / .NET 10

**Framework**: ASP.NET Core minimal APIs with Entity Framework Core

**Persistence**: Existing `ApplicationDbContext`; Azure SQL in production and SQLite in-memory in tests

**Testing**: xUnit in `tests/IS7024_GroupProject.Tests`, using the existing SQLite in-memory pattern and static source-contract tests

**API format**: JSON with camelCase field names; exactly eight public fields per book item

**CORS**: `PublicBooksFeed` policy with `AllowAnyOrigin`, `WithMethods("GET")`, and `AllowAnyHeader`; no credentials

**Constraints**: No new NuGet packages, no migrations, no new Razor Pages, no personal data, no API keys, no caching, and no partner write endpoints

**Rating aggregation**: Count and average only `BookReviews` rows with a non-null valid `Rating` value from 1 through 5; ignore reviews without a rating.

## Constitution Check

*GATE: Must pass before implementation. Re-check after implementation.*

- **Code quality and maintainability**: PASS — use one dedicated DTO, one query class, and one endpoint-mapping extension without changing unrelated page structure.
- **Testing standards**: PASS — cover normal aggregation/order, no-rating and nullable outputs, mixed rated/unrated reviews, missing IDs, exact DTO properties/privacy, anonymous access, and CORS metadata.
- **Consistent user experience**: N/A for user-facing pages; the JSON contract is explicit and privacy-preserving.
- **Performance requirements**: PASS — use asynchronous EF Core queries, `AsNoTracking`, and database-side aggregates instead of loading all reviews.
- **Technology and security constraints**: PASS — target .NET 10, use existing dependencies, expose only a dedicated DTO, allow anonymous GET only, and send no secrets.
- **Development workflow**: PASS when implementation is complete — run focused tests, the full suite, and `dotnet build IS7024_GroupProject.slnx` without changing the constitution.

## Project Structure and File Scope

### New application files

- `Api/BookFeedItem.cs` — public record with exactly `bookId`, `title`, `author`, `googleBooksId`, `coverUrl`, `averageRating`, `ratingCount`, and `readerCount`.
- `Api/BookFeedQuery.cs` — scoped EF Core query service with `GetAllAsync()` and `GetByIdAsync(int id)`, using `AsNoTracking`, database-side aggregates, nullable average handling, one-decimal AwayFromZero rounding, title/author omission, and collection/detail selection rules.
- `Api/BooksEndpoints.cs` — public static `GetBooksAsync(BookFeedQuery query, CancellationToken ct)` returning `Ok<IReadOnlyList<BookFeedItem>>`, public static `GetBookByIdAsync(int id, BookFeedQuery query, CancellationToken ct)` returning `Results<Ok<BookFeedItem>, NotFound>`, and `MapBooksFeed(this WebApplication app)` mapping the anonymous GET collection/detail routes to those handlers with `RequireCors("PublicBooksFeed")`.

### Modified application files

- `Program.cs` — register `BookFeedQuery`, configure `PublicBooksFeed`, call `UseCors()` after `UseRouting`, and call `MapBooksFeed()`; make no unrelated changes.

### New test files

- `tests/IS7024_GroupProject.Tests/Api/BookFeedQueryTests.cs` — SQLite in-memory tests for AC1–AC3, including reader/rating aggregation, ordering, no-rating null average, mixed rated/unrated review aggregation, detail lookup, unlisted detail books, missing/empty title or author omission, and anonymous-compatible query behavior.
- `tests/IS7024_GroupProject.Tests/Api/BookFeedContractTests.cs` — reflection test that `BookFeedItem` exposes exactly the eight allowed properties and no identity/review fields.
- `tests/IS7024_GroupProject.Tests/Api/BooksEndpointsTests.cs` — direct handler tests using the SQLite in-memory setup plus a static contract test that `BooksEndpoints.cs` uses `AllowAnonymous`, `RequireCors("PublicBooksFeed")`, GET routes, and no write mappings.

### Design artifacts

- `research.md` — minimal API, database aggregation, DTO privacy, and feed-only CORS decisions.
- `contracts/books-feed.json` — representative collection/detail JSON contract.
- `quickstart.md` — browser/Postman endpoint checks, 404 validation, and cross-origin DevTools `fetch()` check.
- No `data-model.md` is created because the feature reuses existing entities and adds no schema changes.

## Implementation Sequence

1. Add the SQLite in-memory `BookFeedQueryTests` for The Martian aggregation, no-rating behavior, a book with one rating of 4 plus one unrated review (`ratingCount` 1 and `averageRating` 4.0), collection ordering/filtering, detail lookup/404, unlisted detail behavior, and invalid title/author omission. Run them first and observe the expected failures.
2. Add the `BookFeedItem` exact-property reflection test. Run it before creating the DTO.
3. Add the static `BooksEndpoints.cs` contract test for GET routes, `AllowAnonymous`, `RequireCors("PublicBooksFeed")`, and absence of write mappings. Run it before creating endpoint mappings.
4. Add direct handler tests in `BooksEndpointsTests.cs` using the SQLite in-memory setup: `GetBookByIdAsync(9999)` returns `NotFound`, and `GetBooksAsync` returns `Ok` whose value serializes with `JsonSerializerDefaults.Web` to exactly `bookId`, `title`, `author`, `googleBooksId`, `coverUrl`, `averageRating`, `ratingCount`, and `readerCount`, with no `userId`, `email`, `userName`, or `review` fields. These tests cover AC1, AC3, and AC4 and must precede endpoint implementation.
5. Implement `Api/BookFeedItem.cs` with exactly the eight public contract properties and nullable `coverUrl`/`averageRating`.
6. Implement `Api/BookFeedQuery.cs` with scoped `ApplicationDbContext`, `AsNoTracking`, database-side reader/rating aggregates filtered to non-null ratings from 1 through 5, one-decimal `MidpointRounding.AwayFromZero`, collection ordering, and detail/not-found rules.
7. Implement public static `GetBooksAsync(BookFeedQuery query, CancellationToken ct)` and `GetBookByIdAsync(int id, BookFeedQuery query, CancellationToken ct)` in `Api/BooksEndpoints.cs` with the specified typed results. Implement `MapBooksFeed` so the GET routes map to these handlers and apply anonymous access and `RequireCors("PublicBooksFeed")`.
8. Update `Program.cs` only for query registration, CORS policy/middleware placement, and `MapBooksFeed()`.
9. Run focused API tests, the full xUnit suite, `dotnet build IS7024_GroupProject.slnx`, and the manual checks in `quickstart.md`.

## Acceptance-Criterion Coverage

| Acceptance criterion | Planned coverage |
|---|---|
| AC1 — Reader/rating aggregation for The Martian | `BookFeedQueryTests` with three readers and ratings 4/5 |
| AC2 — No ratings produce null average and zero count | `BookFeedQueryTests` no-rating case |
| AC3 — Missing ID returns 404 | `BookFeedQueryTests` query absence plus direct `GetBookByIdAsync` handler test and route contract |
| AC4 — No personal/review data | `BookFeedContractTests` exact eight-property contract and endpoint DTO-only design |
| AC5 — Anonymous access | Public handler tests plus static endpoint contract test for `AllowAnonymous` |
| AC6 — CORS | `BooksEndpointsTests` named policy metadata plus `Program.cs` configuration and manual cross-origin `fetch()` |

The query test suite also verifies that one rating of 4 plus one review without a rating produces `ratingCount` 1 and `averageRating` 4.0.

## Explicitly Excluded

- No Home, My List, Book Details, or other Razor Page changes.
- No database tables, migrations, schema changes, or persistent data changes.
- No new NuGet packages.
- No POST, PUT, PATCH, DELETE, or other write endpoints.
- No user IDs, emails, names, review text, or entity serialization.
- No cache.
- No API keys or secrets.
- No constitution changes.

