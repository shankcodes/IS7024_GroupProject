# Demo Notes: Unit Test Acceptance-Criteria Review

## Verified

- Empty Home search returns `Please enter a title or author.` and does not call the Google Books service.
- Search title/author forwarding, no-results feedback, unavailable-service feedback, homepage dashboard filtering, and reading-goal behavior are covered by existing `IndexModelTests`.
- Add-to-list creation and duplicate behavior are covered at both the persistence layer and the Razor Page handler layer.
- My List status transitions, finished-date behavior, removal, ownership boundaries, validation, and empty-state wording are covered by `ReadingListModelTests` and `ReadingListPageTests`.
- Open Library cover fallback, ISBN-13/ISBN-10 matching, placeholder behavior, and fallback failure behavior are covered by `GoogleBooksServiceTests`.

## Gap for Demo

BN-11's README criteria for creating, updating, and displaying ratings and reviews cannot be exercised by a unit test in the current implementation. The repository contains review entity models, but it does not contain a Book Details Razor Page, page model handlers, or review workflow to invoke. Adding those application features is outside this Jira item. The gap should be called out during the demo rather than hidden by a test that only verifies entity properties.
