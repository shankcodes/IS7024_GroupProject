# Tasks: BN-18 Books JSON Feed

## Scope

These tasks implement the BN-18 read-only books JSON feed. There are no setup tasks because the existing application, test project, database context, and SQLite in-memory test pattern are reused.

## Ordered Tasks

- [x] **T001 [P] [AC1] Add aggregation and ordering query tests**
  - **File**: `tests/IS7024_GroupProject.Tests/Api/BookFeedQueryTests.cs`
  - Add SQLite in-memory tests for:
	- The Martian on 3 lists with ratings 4 and 5 returns `readerCount` 3, `ratingCount` 2, and `averageRating` 4.5.
	- Books are ordered by higher `readerCount` first, with ties ordered by ascending `title`.
	- Ratings 4, 4, and 5 round to `averageRating` 4.3.
  - **Test first**: These tests must be written and run before implementing `BookFeedQuery`.

- [x] **T002 [P] [AC1, AC2] Add nullable-rating and collection/detail query tests**
  - **File**: `tests/IS7024_GroupProject.Tests/Api/BookFeedQueryTests.cs`
  - Add SQLite in-memory tests for:
	- One review rated 4 plus one review with no rating returns `ratingCount` 1 and `averageRating` 4.0.
	- A book on a reader’s list with no ratings returns `averageRating` `null` and `ratingCount` 0.
	- A book on nobody’s list is absent from `GetAllAsync`, while `GetByIdAsync` returns it with `readerCount` 0.
  - **Test first**: These tests must be written and run before implementing `BookFeedQuery`.

- [x] **T003 [P] [AC3] Add missing-detail query test**
  - **File**: `tests/IS7024_GroupProject.Tests/Api/BookFeedQueryTests.cs`
  - Add a test proving `GetByIdAsync(9999)` returns `null`, establishing the query behavior required for the endpoint’s 404 response.
  - **Test first**: This test must be written and run before implementing `BookFeedQuery` or the endpoint.

- [x] **T004 [P] [AC4] Add the exact DTO contract test**
  - **File**: `tests/IS7024_GroupProject.Tests/Api/BookFeedContractTests.cs`
  - Add a reflection-based test proving `BookFeedItem` has exactly these public properties and no others: `bookId`, `title`, `author`, `googleBooksId`, `coverUrl`, `averageRating`, `ratingCount`, and `readerCount`.
  - **Test first**: This test must be written and run before implementing `Api/BookFeedItem.cs`.

- [x] **T005 [P] [AC5, AC6] Add the endpoint source-contract test**
  - **File**: `tests/IS7024_GroupProject.Tests/Api/BooksEndpointsTests.cs`
  - Add a static source-contract test proving `BooksEndpoints.cs` contains `AllowAnonymous` and `RequireCors("PublicBooksFeed")`, exposes only GET feed routes, and does not add write mappings.
  - **Test first**: This test must be written and run before implementing `Api/BooksEndpoints.cs`.

- [x] **T006 [P] [AC1, AC3, AC4] Add direct endpoint handler tests**
  - **File**: `tests/IS7024_GroupProject.Tests/Api/BooksEndpointsTests.cs`
  - Use the existing SQLite in-memory setup and call the handlers directly:
	- `GetBookByIdAsync(9999)` returns `NotFound`.
	- `GetBooksAsync` returns `Ok` with the expected items.
	- Serialize the `Ok` value with `JsonSerializerDefaults.Web` and assert the JSON property names are exactly `bookId`, `title`, `author`, `googleBooksId`, `coverUrl`, `averageRating`, `ratingCount`, and `readerCount`, with no `userId`, `email`, `userName`, or `review` fields.
  - These tests must be written and run before implementing the endpoint handlers.

- [x] **T007 [AC4] Implement the feed DTO**
  - **File**: `Api/BookFeedItem.cs`
  - Create the public record with exactly `bookId`, `title`, `author`, `googleBooksId`, `coverUrl`, `averageRating`, `ratingCount`, and `readerCount`, using nullable types for `coverUrl` and `averageRating` as required by the contract.
  - Make the tests from T004 pass without exposing identity or review fields.

- [x] **T008 [AC1, AC2, AC3] Implement the database query service**
  - **File**: `Api/BookFeedQuery.cs`
  - Create the scoped query service with `GetAllAsync()` and `GetByIdAsync(int id)` using `ApplicationDbContext`, asynchronous EF Core operations, and `AsNoTracking`.
  - Implement database-side aggregates: distinct reader counts, rating counts and averages from only `BookReviews` with valid `Rating` values 1–5, ignoring unrated reviews, one-decimal `MidpointRounding.AwayFromZero` rounding, null average when there are no ratings, collection eligibility/order, title/author omission, and unlisted detail behavior.
	- Make the tests from T001–T003 pass.

- [x] **T009 [AC3, AC5, AC6] Implement the feed endpoint handlers and mappings**
  - **File**: `Api/BooksEndpoints.cs`
	- Add public static `GetBooksAsync(BookFeedQuery query, CancellationToken ct)` returning `Ok<IReadOnlyList<BookFeedItem>>` and public static `GetBookByIdAsync(int id, BookFeedQuery query, CancellationToken ct)` returning `Results<Ok<BookFeedItem>, NotFound>`.
  - Add `MapBooksFeed(this WebApplication app)` with anonymous `GET /api/books` and `GET /api/books/{id:int}` routes mapped to those handlers, returning JSON 200 responses for results and 404 for missing detail records.
  - Apply `AllowAnonymous()` and `RequireCors("PublicBooksFeed")` to both feed endpoints and add no write routes.
	- Make the tests from T005 and T006 pass.

- [ ] **T010 [AC5, AC6] Register the feed in Program.cs**
  - **File**: `Program.cs`
  - Register `BookFeedQuery` with the appropriate scoped lifetime.
  - Configure the `PublicBooksFeed` CORS policy with any origin, GET, and any headers without credentials.
  - Place CORS middleware correctly in the existing pipeline and call `MapBooksFeed()` without changing unrelated Razor Pages behavior.

- [ ] **T011 [AC1–AC6] Build, test, and manually validate the feature**
  - Run the focused BN-18 API tests, then run:
	- `dotnet build IS7024_GroupProject.slnx`
	- `dotnet test`
  - Complete every manual check in `specs/018-bn-18-books-json-feed/quickstart.md`, including collection/detail responses, 404 behavior, ordering, privacy, anonymous access, and cross-origin access.
  - Confirm no new warnings, no write endpoints, and no changes to the constitution.

## Dependencies and Order

- T001, T002, T003, T004, T005, and T006 are test-first tasks and may be prepared in parallel, but each must precede the implementation task it tests.
- T007 depends on T004.
- T008 depends on T001, T002, and T003.
- T009 depends on T005, T006, T007, and T008.
- T010 depends on T009.
- T011 depends on T007–T010.

## Acceptance-Criterion Coverage

| Acceptance criterion | Tasks |
|---|---|
| AC1 — Reader/rating aggregation, rounding, and ordering | T001, T002, T007, T010 |
| AC2 — No ratings produce `null` average and zero count | T002, T007, T010 |
| AC3 — Detail lookup, unlisted books, and missing ID 404 | T003, T006, T008, T009, T011 |
| AC4 — Exact eight-field public contract and no personal/review data | T004, T006, T007, T011 |
| AC5 — Anonymous access | T005, T009, T010, T011 |
| AC6 — PublicBooksFeed CORS | T005, T009, T010, T011 |
