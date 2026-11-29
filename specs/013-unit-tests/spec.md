# Feature Specification: Unit Tests Based on README Acceptance Criteria

**Feature Branch**: `013-unit-tests`
**Jira**: Unit Tests Based on README Acceptance Criteria
**Status**: Implemented

## User Story

As a developer, I want unit tests based on the README Given/When/Then examples so that each implemented feature is verified and remains verified.

## Acceptance Criteria

1. Existing and new tests cover the acceptance criteria for BN-7, BN-9, BN-10, BN-11, BN-12, and BN-14, or document an unimplemented gap.
2. The complete test project passes when run on the final main branch.
3. Empty search verifies the exact message `Please enter a title or author.` and makes no service request.
4. Any uncovered criterion is either tested or recorded in [demo-notes.md](demo-notes.md).

## Scope

- Review and extend the existing xUnit tests only where coverage is missing.
- Reuse the current SQLite fixtures, fake Google Books service, and existing test helpers.
- Do not add application features, UI redesigns, database changes, or new dependencies.

## Coverage Result

- BN-7: Covered by `IndexModelTests` and existing rendered cover/search behavior tests.
- BN-9: Covered by existing persistence tests and `IndexModelTests`, including the page-handler success and duplicate paths added for this feature.
- BN-10: Covered by `ReadingListModelTests` and `ReadingListPageTests`.
- BN-11: Gap documented in [demo-notes.md](demo-notes.md); rating/review page behavior is not implemented in the current application.
- BN-12: Covered by `GoogleBooksServiceTests`, including ISBN-13, ISBN-10, placeholder, and service-failure behavior.
- BN-14: Covered by `IndexModelTests` for goal creation, update, invalid values, counts, progress, and signed-out behavior.
