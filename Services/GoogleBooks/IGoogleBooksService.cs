namespace IS7024_GroupProject.Services.GoogleBooks;

public interface IGoogleBooksService
{
    // Searches Google Books by title or author. Never throws for API problems;
    // check the returned Status instead.
    Task<BookSearchResult> SearchAsync(string? query, CancellationToken cancellationToken = default);

    // Retrieves one volume by its Google Books volume ID. Returns null when the
    // volume cannot be retrieved or does not contain usable book information.
    Task<BookSearchItem?> GetByIdAsync(string? volumeId, CancellationToken cancellationToken = default);
}
