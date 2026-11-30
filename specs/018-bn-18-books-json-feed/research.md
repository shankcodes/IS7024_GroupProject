# Research: BN-18 Books JSON Feed

## Decision 1: Use minimal API route mappings

- **Decision**: Add a small `MapBooksFeed` extension that maps the two read-only endpoints directly on `WebApplication`.
- **Rationale**: The feature is an HTTP JSON integration surface, not a Razor Page. Minimal API mappings avoid controllers, views, and unrelated application structure while supporting `AllowAnonymous`, CORS metadata, `Results.Ok`, and `Results.NotFound`.
- **Alternatives considered**: MVC/API controllers would add more ceremony and files; Razor Pages are out of scope because the feature has no page UI.

## Decision 2: Aggregate in the database query

- **Decision**: Keep aggregation in `BookFeedQuery` using EF Core projections with `AsNoTracking`, filtered reading-list counts, and rating aggregates rather than loading all reviews into memory.
- **Rationale**: Database-side aggregation minimizes memory use and transfer size, works for Azure SQL production and SQLite in-memory tests, and satisfies the performance principle.
- **Alternatives considered**: Loading books, lists, and reviews into memory would be simpler to write but less efficient and harder to validate for larger datasets.

## Decision 3: Limit CORS to the public read feed

- **Decision**: Register a `PublicBooksFeed` policy with `AllowAnyOrigin`, `WithMethods("GET")`, and `AllowAnyHeader`; apply it only to the two feed endpoints with `RequireCors("PublicBooksFeed")`.
- **Rationale**: The consuming browser application needs cross-origin reads, while the feature must not broaden write access or allow credentials.
- **Alternatives considered**: Allowing CORS globally would affect unrelated application routes; configured-origin lists would not meet the specified any-origin requirement.

## Decision 4: Expose a dedicated public DTO

- **Decision**: Return `BookFeedItem` with exactly eight fields and no entity types, user fields, or review text.
- **Rationale**: A dedicated contract prevents accidental personal-data exposure and makes the camelCase feed schema stable and testable.
- **Alternatives considered**: Returning EF entities risks exposing navigation properties and sensitive fields; anonymous objects make the contract less explicit.

## Decision 5: Count only numeric ratings

- **Decision**: `ratingCount` and `averageRating` use only `BookReviews` rows whose `Rating` has a value in the valid 1–5 range. Reviews without a rating are ignored.
- **Rationale**: This matches the existing `BookDetailsModel` interpretation of “ratings” and keeps the feed’s aggregates consistent with the existing Book Details behavior. A book with one review rated 4 and one review without a rating therefore reports `ratingCount` 1 and `averageRating` 4.0.
- **Alternatives considered**: Counting unrated reviews or treating them as zero would mislabel review records as ratings and would lower averages incorrectly.
