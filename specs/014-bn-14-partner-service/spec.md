# Feature Specification: MetroBiz Advisor Partner Page

**Feature Branch**: `014-bn-14-partner-service`

**Created**: 2026-11-16

**Status**: Draft

**Input**: Jira BN-14: As a visitor, I want to see data from our partner team's MetroBiz Advisor service on its own BookNest page so that I can see BookNest working with another team's API.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - View partner analyses (Priority: P1)

As a BookNest visitor, I want to view saved analyses from the MetroBiz Advisor partner service on a dedicated page so that I can see BookNest working with another team's API.

**Why this priority**: Reading and displaying the partner's data is the primary purpose of BN-14.

**Independent Test**: Provide a valid partner history response, open `/Partner`, and verify that every returned analysis appears in a table with all required fields and in the partner's returned order.

**Acceptance Scenarios**:

1. **Given** the partner returns analyses, **When** I open `/Partner`, **Then** I see a table with neighborhood, business type, reported crimes, building permits, safety score, growth score, and overall score for each analysis, in the order returned by the partner.

---

### User Story 2 - Explain an empty partner history (Priority: P1)

As a visitor, I want a clear message when the partner has no saved analyses so that I understand that there is no partner data to display yet.

**Why this priority**: An explicit empty state distinguishes an empty partner history from a broken page.

**Independent Test**: Provide an empty partner response, open `/Partner`, and verify the specified empty-state message.

**Acceptance Scenarios**:

1. **Given** the partner returns an empty list, **When** I open `/Partner`, **Then** I see "No analyses available from MetroBiz Advisor yet.".

---

### User Story 3 - Keep the partner page usable during service failure (Priority: P1)

As a visitor, I want a friendly message when the partner service cannot be read so that I do not see an error page.

**Why this priority**: A partner outage or malformed response must not make the BookNest page fail.

**Independent Test**: Simulate a partner outage, a response taking longer than five seconds, and invalid JSON, then open `/Partner` and verify the unavailable message appears without an error page.

**Acceptance Scenarios**:

1. **Given** the partner service is down, **When** I open `/Partner`, **Then** I see "The partner service isn't available right now." and no error page.
2. **Given** the partner service takes longer than five seconds to respond, **When** I open `/Partner`, **Then** I see "The partner service isn't available right now." and no error page.
3. **Given** the partner service returns invalid JSON, **When** I open `/Partner`, **Then** I see "The partner service isn't available right now." and no error page.

---

### User Story 4 - Navigate to the partner page (Priority: P1)

As a BookNest visitor, I want a Partner link in the navigation so that I can open the partner page from any BookNest page.

**Why this priority**: A consistent site-wide navigation link makes the new page discoverable for signed-in and signed-out visitors.

**Independent Test**: Render any BookNest page and verify that the navbar contains a Partner link targeting `/Partner`.

**Acceptance Scenarios**:

1. **Given** any BookNest page is displayed, **When** I look at the navbar, **Then** a "Partner" link opens `/Partner`.

### Edge Cases

- The partner returns analyses containing unknown JSON fields; unknown fields are ignored.
- The partner returns a valid analysis with a missing value; the corresponding table cell displays `—`.
- Scores display with one decimal place.
- Reported crimes and building permits display as whole numbers.
- Every analysis is displayed exactly once in the order returned; there is no business-type filtering, ranking, or de-duplication.
- The partner returns an empty list; the specified empty message is displayed.
- The partner returns invalid JSON, a non-success response, or a request timeout; the specified unavailable message is displayed without an error page.
- The page is visible to signed-in and signed-out visitors.
- The feature does not cache partner analyses.
- BookNest never sends a write request to the partner service.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The `/Partner` page MUST request saved analyses from MetroBiz Advisor using HTTP GET at `https://metro-biz-advisor-is7024-e5gcbdfqhuaddggw.mexicocentral-01.azurewebsites.net/api/history`.
- **FR-002**: BookNest MUST only read from the partner service and MUST NOT send POST requests or otherwise modify partner data.
- **FR-003**: The partner request MUST NOT require or send an API key.
- **FR-004**: The `/Partner` page MUST display every analysis returned by the partner in the order returned, without filtering by business type, ranking, or de-duplication.
- **FR-005**: The analysis table MUST include neighborhood, business type, reported crimes, building permits, safety score, growth score, and overall score columns.
- **FR-006**: Scores MUST display with one decimal place.
- **FR-007**: Reported crimes and building permits MUST display as whole numbers.
- **FR-008**: Missing analysis values MUST display as `—`.
- **FR-009**: Unknown JSON fields MUST be ignored.
- **FR-010**: For a successful empty partner list, `/Partner` MUST display "No analyses available from MetroBiz Advisor yet.".
- **FR-011**: When the partner is down, takes longer than five seconds, returns invalid JSON, or returns another non-success response, `/Partner` MUST display "The partner service isn't available right now." and MUST NOT display an error page.
- **FR-012**: The `/Partner` page MUST be accessible to both signed-in and signed-out visitors.
- **FR-013**: The feature MUST NOT cache partner analyses.
- **FR-014**: Every BookNest page's navbar MUST include a "Partner" link that opens `/Partner`.
- **FR-015**: The feature MUST add no database tables, migrations, or other persistent data changes.
- **FR-016**: The feature MUST not change Home, My List, or Book Details behavior or pages, except for the shared navbar link required by FR-014.

### Key Entities

- **Partner analysis**: A saved MetroBiz Advisor record containing neighborhood, business type, reported crimes, building permits, safety score, growth score, and overall score.
- **Partner analysis result**: The page-facing collection and status representing a successful, empty, or unavailable history response.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% of valid partner analyses returned in a test response appear exactly once in the `/Partner` table and retain the response order.
- **SC-002**: 100% of successful empty-list responses display "No analyses available from MetroBiz Advisor yet.".
- **SC-003**: 100% of simulated partner downtime, responses exceeding five seconds, invalid JSON, and other non-success responses display "The partner service isn't available right now." without an error page.
- **SC-004**: 100% of rendered BookNest page navbars include a working Partner link to `/Partner` for signed-in and signed-out visitors.
- **SC-005**: 100% of displayed scores use one decimal place, counts use whole-number formatting, and missing values use `—`.
- **SC-006**: The feature sends no partner write requests, creates no persistent data, and performs no caching.

## Assumptions

- The MetroBiz Advisor endpoint is available over HTTPS and does not require an API key.
- The endpoint returns a JSON list of saved analyses in newest-first order.
- Each analysis uses the fields `neighborhood`, `businessType`, `reportedCrimes`, `buildingPermits`, `safetyScore`, `growthScore`, and `overallScore`.
- Numeric score values are represented as numbers and may contain fractional values; counts are represented as whole-number values.
- Missing values may be null or absent and are displayed as `—`.
- Unknown JSON properties may be present and are ignored.
- The existing BookNest layout is shared by the site's Razor Pages and is the appropriate location for the single Partner navigation link.
- The page is intentionally read-only and does not persist or cache the partner response.
