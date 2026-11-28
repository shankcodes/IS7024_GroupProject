# Research: BN-14 MetroBiz Advisor Partner Page

## Decision 1: Use a read-only GET for saved analyses

- **Decision**: Request the partner history endpoint with `GET /api/history` using the configured MetroBiz base URL.
- **Rationale**: BN-14 demonstrates reading another team's saved data. GET matches the partner contract and does not create or modify analyses.
- **Alternatives considered**:
  - POSTing to generate or save an analysis: rejected because BookNest only reads partner data and must never write to the partner.
  - Persisting a local copy: rejected because the feature has no database or migration scope and the page should display the current response.

## Decision 2: Use the existing typed HttpClient pattern with a five-second timeout

- **Decision**: Register `IMetroBizService` and `MetroBizService` as a typed HttpClient, configure `BaseAddress` from `MetroBiz:BaseUrl`, and set `Timeout` to five seconds.
- **Rationale**: This follows the existing Google Books service pattern, keeps HTTP concerns out of the Razor Page, and enforces the slow-service acceptance criterion.
- **Alternatives considered**:
  - Using the default HttpClient timeout: rejected because the requirement has an explicit five-second threshold.
  - Calling HttpClient directly from `Partner.cshtml.cs`: rejected because it duplicates transport logic and weakens focused service testing.

## Decision 3: Convert partner failures into an Unavailable result

- **Decision**: Treat non-success HTTP responses, `HttpRequestException`, timeout `TaskCanceledException`, and `JsonException` as `Unavailable`; log a warning and return a page-safe result instead of throwing.
- **Rationale**: `/Partner` must show the required friendly message and no error page when the service is down, slow, or malformed.
- **Alternatives considered**:
  - Showing raw exception details: rejected because they are not user-facing diagnostics and may expose implementation details.
  - Retrying automatically: rejected because retries can exceed the five-second responsiveness goal and create unnecessary partner traffic.

## Decision 4: Preserve the partner response exactly

- **Decision**: Deserialize each returned analysis into a nullable DTO and preserve the list order. Do not filter by business type, rank, or de-duplicate.
- **Rationale**: AC1 requires every returned analysis in newest-first order, and the clarified scope explicitly rejects product-side selection rules.
- **Alternatives considered**:
  - Filtering or ranking for reading spots: rejected because the revised story is a general partner-data demonstration.
  - De-duplicating neighborhoods: rejected because every returned analysis must be displayed.

## Decision 5: Keep missing values displayable and unknown fields harmless

- **Decision**: Use nullable numeric DTO properties for reported crimes, building permits, safety score, growth score, and overall score. Configure JSON deserialization to ignore unknown properties. Render missing values as `—`, scores with one decimal place, and counts as whole numbers.
- **Rationale**: The partner payload may omit values or evolve with additional fields, while the page must remain readable and stable.
- **Alternatives considered**:
  - Non-nullable numeric properties: rejected because missing values would be indistinguishable from zero or could fail deserialization.
  - Rejecting unknown JSON fields: rejected because unrelated partner additions should not break the page.

## Decision 6: Do not cache partner analyses

- **Decision**: Fetch the partner history for each `/Partner` request and do not add application or database caching.
- **Rationale**: The scope requires current partner data and explicitly excludes caching and persistence.
- **Alternatives considered**:
  - In-memory or response caching: rejected because it could display stale data and is outside the story.
