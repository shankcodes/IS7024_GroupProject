# Quickstart: BN-14 MetroBiz Advisor Partner Page

## Prerequisites

- .NET 10 SDK
- Visual Studio 2026 or the .NET CLI
- Network access to the MetroBiz Advisor endpoint
- Postman or another HTTP client

## Postman partner check

1. Create a new Postman request.
2. Select method `GET`.
3. Use this URL:
   `https://metro-biz-advisor-is7024-e5gcbdfqhuaddggw.mexicocentral-01.azurewebsites.net/api/history`
4. Do not add an API key or authentication header.
5. Send the request.
6. Confirm the response is successful JSON containing analyses with the fields `neighborhood`, `businessType`, `reportedCrimes`, `buildingPermits`, `safetyScore`, `growthScore`, and `overallScore`.
7. Confirm this check sends no POST or other write request.

## Run BookNest

From the repository root:

```powershell
dotnet run
```

Open the HTTPS URL printed by the application.

## Validate `/Partner`

1. Open `/Partner` while signed out.
2. Confirm the page loads without authentication and displays a table when the partner returns analyses.
3. Confirm the table has a caption and column headers for:
   - Neighborhood
   - Business type
   - Reported crimes
   - Building permits
   - Safety score
   - Growth score
   - Overall score
4. Confirm analyses appear in the same order as the partner response.
5. Confirm scores use one decimal place, counts use whole numbers, and missing values display as `—`.
6. Confirm the page displays the short credit `Data from MetroBiz Advisor`.
7. Sign in and confirm `/Partner` remains available to authenticated visitors.
8. From any BookNest page, confirm the navbar contains a `Partner` link that opens `/Partner`.

## Validate the empty state

Use a test response containing an empty list. Reload `/Partner` and confirm it displays:

`No analyses available from MetroBiz Advisor yet.`

## Validate the unavailable state with a wrong BaseUrl

1. Temporarily change `MetroBiz:BaseUrl` in `appsettings.json` to a wrong or unreachable base URL, preserving the `api/history` relative path.
2. Run the application again.
3. Open `/Partner`.
4. Confirm it displays:

   `The partner service isn't available right now.`

5. Confirm no exception/error page is shown.
6. Confirm Home, My List, and Book Details remain available.
7. Restore the correct MetroBiz base URL after testing.

Automated tests should separately cover invalid JSON, a non-success response, and a delayed response exceeding the five-second timeout.

## Automated validation

```powershell
dotnet test tests/IS7024_GroupProject.Tests/IS7024_GroupProject.Tests.csproj
dotnet build
```

Expected results:

- Service tests cover GET mapping, response order, nullable/missing values, unknown fields, empty data, invalid JSON, non-success responses, timeouts, and no partner writes.
- Partner page tests cover all table fields, formatting, exact messages, and public access.
- The full test suite passes and the solution builds without new warnings.
