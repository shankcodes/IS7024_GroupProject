namespace IS7024_GroupProject.Api;

public sealed record BookFeedItem(
    int BookId,
    string Title,
    string Author,
    string GoogleBooksId,
    string? CoverUrl,
    double? AverageRating,
    int RatingCount,
    int ReaderCount);