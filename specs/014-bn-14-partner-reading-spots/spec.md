# Feature Specification: Partner Reading Spots on Home

**Feature Branch**: `014-bn-14-partner-reading-spots`

**Created**: 2026-11-16

**Status**: Draft

**Input**: Jira BN-14: As a reader in Cincinnati, I want to see good neighborhoods for coffee-shop reading spots on the Home page so that I can find a place to read.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Show recommended Cincinnati reading spots (Priority: P1)

As a reader in Cincinnati, I want to see neighborhoods with strong coffee-shop analysis scores so that I can choose a good place to read.

**Why this priority**: Showing useful reading-spot recommendations is the primary value of the feature.

**Independent Test**: Load the Home page with Coffee Shop analyses for Over-the-Rhine, Oakley, and Hyde Park and verify that the suggestions are ordered by overall score and show each neighborhood's overall and safety scores.

**Acceptance Scenarios**:

1. **Given** the partner returns Coffee Shop analyses for Over-the-Rhine with an overall score of 72, Oakley with 85, and Hyde Park with 80, **When** the reader opens Home, **Then** a "Places to read in Cincinnati" card lists Oakley, Hyde Park, and Over-the-Rhine in that order and shows each neighborhood's overall and safety scores.
2. **Given** the partner returns more than three Coffee Shop neighborhoods, **When** the reader opens Home, **Then** the card shows only the three neighborhoods with the highest overall scores.

---

### User Story 2 - Use the newest neighborhood analysis (Priority: P1)

As a reader, I want recommendations to use the newest analysis for each neighborhood so that the displayed scores reflect the latest available information.

**Why this priority**: Showing stale scores could lead readers to make decisions using outdated safety and growth information.

**Independent Test**: Load the Home page with two Coffee Shop analyses for the same neighborhood and verify that only the newest record is used.

**Acceptance Scenarios**:

1. **Given** the partner returns two Coffee Shop analyses for the same neighborhood in newest-first order, **When** the Home page loads, **Then** only the newest analysis for that neighborhood is used in the suggestions.

---

### User Story 3 - Explain when no suggestions are available (Priority: P1)

As a reader, I want clear feedback when there are no eligible partner analyses so that I understand why no reading spots are shown.

**Why this priority**: A clear empty state prevents the recommendation card from appearing broken or misleading.

**Independent Test**: Load the Home page with only non-coffee-shop analyses and verify that the card displays the specified empty-state message.

**Acceptance Scenarios**:

1. **Given** the partner returns only Restaurant analyses, **When** the Home page loads, **Then** the card says "No reading spot suggestions yet."

---

### User Story 4 - Keep Home usable when the partner is unavailable (Priority: P1)

As a reader, I want the Home page and its existing features to remain usable when the partner service cannot provide recommendations.

**Why this priority**: A partner outage must not prevent readers from searching for books or using the dashboard.

**Independent Test**: Simulate a partner timeout, service failure, or invalid JSON response and verify the specified unavailable message appears while search and dashboard functionality remains available.

**Acceptance Scenarios**:

1. **Given** the partner service is down, **When** the Home page loads, **Then** the card says "Reading spot suggestions aren't available right now." and the existing search and dashboard remain usable.
2. **Given** the partner service takes longer than 5 seconds to respond, **When** the Home page loads, **Then** the card says "Reading spot suggestions aren't available right now." and the existing search and dashboard remain usable.
3. **Given** the partner service returns invalid JSON, **When** the Home page loads, **Then** the card says "Reading spot suggestions aren't available right now." and the existing search and dashboard remain usable.

### Edge Cases

- The partner returns no analyses; the card uses "No reading spot suggestions yet."
- The partner returns analyses with mixed business types; only records whose business type is Coffee Shop are eligible.
- The partner returns duplicate Coffee Shop analyses for a neighborhood; the first record is used because the partner contract returns saved analyses newest first.
- The partner returns more than three eligible neighborhoods; only the top three by overall score are displayed.
- Multiple neighborhoods have the same overall score; their relative order follows the partner's newest-first order unless a more specific product rule is provided.
- A valid analysis has scores at the supported boundaries of 0 or 100; the scores are displayed without transformation.
- The partner returns an empty or malformed response; the unavailable message is displayed and existing Home functionality remains available.
- The partner response contains an unrecognized business type; that record is ignored as not eligible for reading-spot suggestions.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The Home page MUST request saved analyses from the partner MetroBiz Advisor history endpoint using an HTTP GET request to `https://metro-biz-advisor-is7024-e5gcbdfqhuaddggw.mexicocentral-01.azurewebsites.net/api/history`.
- **FR-002**: The feature MUST be read-only and MUST NOT send POST requests or modify partner data.
- **FR-003**: The feature MUST NOT require or use an API key for the partner history request.
- **FR-004**: The Home page MUST consider only analyses whose business type is Coffee Shop when generating reading-spot suggestions.
- **FR-005**: The Home page MUST use the newest Coffee Shop analysis for each neighborhood. Because the partner returns saved analyses newest first, the first eligible record for a neighborhood MUST be retained and later duplicate records MUST be ignored.
- **FR-006**: The Home page MUST order eligible neighborhood suggestions by descending overall score.
- **FR-007**: The Home page MUST display no more than three neighborhood suggestions.
- **FR-008**: Each displayed suggestion MUST include the neighborhood name, overall score, and safety score.
- **FR-009**: When no Coffee Shop analyses are available, the Home page MUST display "No reading spot suggestions yet."
- **FR-010**: When the partner is down, takes longer than 5 seconds, or returns invalid JSON, the Home page MUST display "Reading spot suggestions aren't available right now.".
- **FR-011**: A partner failure MUST NOT prevent the existing book search or dashboard functionality from loading and remaining usable.
- **FR-012**: The feature MUST preserve the existing Home page experience outside the reading-spot suggestion card.
- **FR-013**: The feature MUST NOT add database tables, migrations, or other persistent data requirements.

### Key Entities

- **Partner analysis**: A saved MetroBiz Advisor analysis containing a neighborhood, business type, reported crimes, building permits, safety score, growth score, and overall score.
- **Reading-spot suggestion**: A Home-page recommendation derived from the newest eligible Coffee Shop analysis for a neighborhood and containing the neighborhood name, overall score, and safety score.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: For the defined three-neighborhood example, 100% of Home-page loads display Oakley, Hyde Park, and Over-the-Rhine in descending overall-score order with their overall and safety scores.
- **SC-002**: For duplicate-neighborhood input, 100% of displayed neighborhoods use only the newest partner analysis and appear at most once.
- **SC-003**: For responses containing no Coffee Shop analyses, 100% of Home-page loads display "No reading spot suggestions yet.".
- **SC-004**: For partner downtime, responses exceeding 5 seconds, and invalid JSON, 100% of Home-page loads display the unavailable message while existing search and dashboard functionality remains usable.
- **SC-005**: For any valid response with more than three eligible neighborhoods, 100% of displayed suggestions are among the three highest overall scores.
- **SC-006**: The feature makes no persistent data changes and sends no partner write requests.

## Assumptions

- The partner history endpoint returns a JSON collection of saved analyses newest first.
- The partner response uses the fields `neighborhood`, `businessType`, `reportedCrimes`, `buildingPermits`, `safetyScore`, `growthScore`, and `overallScore`.
- `safetyScore`, `growthScore`, and `overallScore` are numeric scores from 0 through 100.
- A business type value of `Coffee Shop` identifies an analysis eligible for reading-spot suggestions; other business types are excluded.
- The partner service requires no API key and is available over HTTPS.
- The existing Home page contains the book search and dashboard functionality that must remain usable during partner failure.
- A five-second timeout includes the partner request duration; the exact client timeout mechanism is an implementation concern.
- The Home page can display the recommendation card without persisting partner analyses locally.
- This feature is limited to Cincinnati reading-spot suggestions and does not add general location selection or partner search functionality.
