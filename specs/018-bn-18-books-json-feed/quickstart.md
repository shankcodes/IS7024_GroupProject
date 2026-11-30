# Quickstart: BN-18 Books JSON Feed

## Prerequisites

- Run the BookNest application with the configured Azure SQL or local development database.
- Ensure the database contains at least one book and at least one reading-list entry.
- Use an anonymous client; no API key or login is required.

## Check the collection endpoint

1. Start the application.
2. Open `https://localhost:<port>/api/books` in a browser, or send:

   ```powershell
   Invoke-RestMethod https://localhost:<port>/api/books
   ```

3. Verify that the response is a JSON array with camelCase fields:
   `bookId`, `title`, `author`, `googleBooksId`, `coverUrl`, `averageRating`, `ratingCount`, and `readerCount`.
4. Verify that listed books are ordered by `readerCount` descending and then `title` ascending.
5. Verify that no user IDs, email addresses, names, or review text appear.
6. Verify the rating aggregation rule with test data containing one review rated 4 and one review without a rating: the response must show `ratingCount` 1 and `averageRating` 4.0.

## Check the detail endpoint

1. Choose an existing `bookId` from the collection response.
2. Open `https://localhost:<port>/api/books/<bookId>` in a browser or request it with Postman.
3. Verify that the response contains the same eight public fields and aggregate values.
4. Request `https://localhost:<port>/api/books/9999` and verify HTTP 404.

## Check CORS from another site

1. Open a different site in a browser tab, such as a local page served from another origin.
2. Open that page’s DevTools console.
3. Run:

   ```javascript
   fetch('https://localhost:<port>/api/books')
	 .then(response => response.json())
	 .then(data => console.log(data));
   ```

4. Verify that the browser permits the cross-origin GET and logs the JSON array. The response must not require credentials.

## Automated validation

Run the SQLite in-memory `BookFeedQueryTests`, the `BookFeedItem` property contract test, and the static `BooksEndpoints.cs` contract test. Then run the full solution build and test suite before completion.
