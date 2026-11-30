# Feature Specification: BookNest Books JSON Feed

**Feature Branch**: `018-bn-18-books-json-feed`
**Created**: 2026-11-28
**Status**: Draft
**Input**: Jira BN-18: As another IS7024 team, I want a read-only JSON feed of BookNest books and ratings so that I can use the data in my own project.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Read the books feed (Priority: P1)

As another IS7024 team, I want to retrieve BookNest books and rating summaries as JSON so that I can use the data in my own project.

**Why this priority**: The collection feed is the primary integration surface for BN-18.

**Independent Test**: Place books on reader lists, add ratings, call `GET /api/books`, and verify that each returned book contains the required public fields, aggregates, and ordering.

**Acceptance Scenarios**:

1. **Given** “The Martian” is on 3 readers’ lists and has ratings of 4 and 5, **When** I call `GET /api/books`, **Then** it appears with `readerCount` 3, `ratingCount` 2, and `averageRating` 4.5.
2. **Given** a book is on at least one reader’s list and has no ratings, **When** I call `GET /api/books`, **Then** its `averageRating` is `null` and its `ratingCount` is 0.
3. **Given** a book has one review rated 4 and one review without a rating, **When** I call `GET /api/books`, **Then** its `ratingCount` is 1 and its `averageRating` is 4.0.
4. **Given** multiple books are eligible for the feed, **When** I call `GET /api/books`, **Then** every eligible book appears once, ordered by `readerCount` descending and then `title` ascending.

---

### User Story 2 - Read one book by ID (Priority: P1)

As another IS7024 team, I want to retrieve one BookNest book by its ID so that I can request a specific record from the feed.

**Why this priority**: Consumers need a stable detail endpoint in addition to the collection feed.

**Independent Test**: Create a book with a known BookNest ID, call `GET /api/books/{id}`, and verify the required public representation; call the endpoint with a nonexistent ID and verify a 404 response.

**Acceptance Scenarios**:

1. **Given** a book exists with the requested BookNest ID, **When** I call `GET /api/books/{id}`, **Then** the endpoint returns that book as JSON with the required fields and rating/reader aggregates.
2. **Given** no book has ID 9999, **When** I call `GET /api/books/9999`, **Then** the endpoint returns HTTP 404.

---

### User Story 3 - Consume the feed without authentication or personal data (Priority: P1)

As another IS7024 team, I want the feed to be public and privacy-preserving so that I can consume it without user credentials and without receiving personal data.

**Why this priority**: The feed is an inter-team integration contract and must not expose BookNest identity or review information.

**Independent Test**: Call both endpoints as an anonymous client and inspect the JSON response for the complete public book schema and absence of user or review details.

**Acceptance Scenarios**:

1. **Given** I am not signed in, **When** I call either endpoint, **Then** the endpoint returns data without asking me to log in.
2. **Given** either endpoint returns a book, **When** I read the JSON, **Then** it contains no user IDs, email addresses, names, or review text.

---

### User Story 4 - Call the feed from another web origin (Priority: P1)

As another IS7024 team, I want browser clients hosted on another site to call the feed so that I can integrate the data into my web project.

**Why this priority**: Cross-origin browser access is required for the consuming team’s web application.

**Independent Test**: Send a CORS preflight/request from another origin to `GET /api/books` and verify that the response permits the request.

**Acceptance Scenarios**:

1. **Given** a web page on another site, **When** it calls `GET /api/books` from the browser, **Then** the request is allowed by CORS.

## Functional Requirements

- **FR-001**: The application MUST expose `GET /api/books` as a read-only JSON endpoint.
- **FR-002**: The application MUST expose `GET /api/books/{id}` as a read-only JSON endpoint using the BookNest book ID.
- **FR-003**: Both endpoints MUST return JSON with camelCase field names.
- **FR-004**: `GET /api/books` MUST include every book that appears on at least one reader’s list, and MUST NOT include books with no reader-list entry.
- **FR-005**: The collection response MUST contain each eligible book exactly once.
- **FR-006**: The collection response MUST be ordered by `readerCount` from highest to lowest, then by `title` in ascending order, then by `bookId` in ascending order.
- **FR-007**: The detail response MUST return the requested book when its BookNest ID exists.
- **FR-008**: The detail endpoint MUST return HTTP 404 when no book has the requested ID.
- **FR-008a**: `GET /api/books/{id}` MUST return an existing book even when it is not present on any reader’s list.
- **FR-009**: Each book representation MUST contain exactly these public fields: `bookId`, `title`, `author`, `googleBooksId`, `coverUrl`, `averageRating`, `ratingCount`, and `readerCount`.
- **FR-009a**: Books with a null or empty `title` or `author` MUST be omitted from endpoint responses; for `GET /api/books/{id}`, the omitted record MUST be treated as not found and return HTTP 404.
- **FR-010**: `coverUrl` MUST be nullable.
- **FR-011**: `averageRating` MUST be nullable when the book has no ratings and MUST be rounded to one decimal place when ratings exist.
- **FR-012**: `ratingCount` MUST equal the number of `BookReviews` records whose `Rating` has a value from 1 through 5; reviews without a rating MUST be ignored.
- **FR-013**: `readerCount` MUST equal the number of distinct readers whose lists contain the book.
- **FR-013a**: `averageRating` MUST be calculated only from `BookReviews` records whose `Rating` has a value from 1 through 5; reviews without a rating MUST be ignored.
- **FR-013c**: For an existing book returned by `GET /api/books/{id}` that is on no reader’s list, `readerCount` MUST be 0 while available rating records still contribute to `ratingCount` and `averageRating`.
- **FR-014**: The endpoints MUST NOT return user IDs, email addresses, user names, or review text.
- **FR-015**: Both endpoints MUST be accessible without authentication and MUST NOT redirect anonymous callers to login.
- **FR-016**: The API MUST allow browser requests from any web origin through CORS for `GET /api/books` and the related feed endpoints, without allowing credentials.
- **FR-017**: The API MUST support only read operations for this feature and MUST NOT add POST, PUT, PATCH, DELETE, or other write endpoints for partner consumption.
- **FR-018**: The feature MUST read the existing `Books`, `ReadingLists`, and `BookReviews` data and MUST NOT add database tables, migrations, or persistent data changes.
- **FR-019**: The feature MUST NOT add caching for the feed or book detail response.
- **FR-020**: The feature MUST NOT require or send an API key or other secret for callers.

## Key Entities

- **Book**: An existing BookNest book record identified by its BookNest ID and containing title, author, Google Books ID, and an optional cover URL.
- **Reading list entry**: An existing association between a reader and a book. Each distinct reader contributes at most one to `readerCount` for a book.
- **Book rating**: An existing rating associated with a book. Ratings contribute to `ratingCount` and `averageRating`; review text is never included in the feed.
- **Book feed item**: The public JSON representation containing the eight fields defined by FR-009 and no personal or review data.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A valid collection response includes every book with at least one reading-list entry exactly once and excludes books with no reading-list entry.
- **SC-002**: For a book on 3 readers’ lists with ratings of 4 and 5, the collection response reports `readerCount` 3, `ratingCount` 2, and `averageRating` 4.5.
- **SC-003**: For a listed book with no ratings, the collection response reports `ratingCount` 0 and `averageRating` `null`.
- **SC-004**: The collection response ordering is correct for all returned records: descending `readerCount`, followed by ascending `title` for ties.
- **SC-005**: An existing book detail request returns the required eight-field JSON representation, while a nonexistent ID such as 9999 returns HTTP 404.
- **SC-006**: Anonymous requests to both endpoints receive JSON/data responses without authentication challenges or login redirects.
- **SC-007**: Responses contain no user IDs, email addresses, names, or review text.
- **SC-008**: A browser request from another origin to the books feed is permitted by the configured CORS policy.
- **SC-009**: The feature introduces no new database tables, migrations, pages, NuGet packages, cache, secrets, or partner write operations.

## Assumptions

- BookNest IDs are the existing `Book` entity IDs and are exposed as `bookId`.
- A reader is counted once per book even if the underlying data contains multiple list records for that reader.
- Ratings are the existing `BookReviews` records whose `Rating` has a value from 1 through 5; reviews without a rating are ignored for both `ratingCount` and `averageRating`, matching the existing Book Details calculation. Review text and reviewer identity are excluded from all API contracts.
- An existing book may be returned by `GET /api/books/{id}` even if no reader currently has it on a reading list.
- An unlisted detail book reports `readerCount` 0 while retaining available rating aggregates.
- Books with a null or empty `Title` or `Author` are omitted from the collection and treated as not found by the detail endpoint.
- JSON serialization is configured to emit camelCase property names for the endpoints.
- CORS allows any origin without credentials and does not expose secrets or require a new package.
- The endpoints are intended for public read access and do not require authentication or authorization.

## Out of Scope

- No new Razor Pages or other user-facing pages.
- No changes to Home, My List, Book Details, or existing page behavior.
- No database tables, migrations, schema changes, or persistent data changes.
- No POST, PUT, PATCH, DELETE, or other partner write endpoints.
- No user IDs, email addresses, names, review text, or other personal data in responses.
- No new NuGet packages.
- No caching of books, ratings, or feed responses.
- No API keys, authentication headers, or other secrets.
- No modifications to `.specify/memory/constitution.md`.
