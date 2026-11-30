using IS7024_GroupProject.Data;
using Microsoft.EntityFrameworkCore;

namespace IS7024_GroupProject.Api;

public sealed class BookFeedQuery(ApplicationDbContext dbContext)
{
    public async Task<IReadOnlyList<BookFeedItem>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await CreateQuery()
            .Where(book => book.ReaderCount > 0)
            .OrderByDescending(book => book.ReaderCount)
            .ThenBy(book => book.Title)
            .ThenBy(book => book.BookId)
            .ToListAsync(cancellationToken);

        return rows.Select(CreateItem).ToArray();
    }

    public async Task<BookFeedItem?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var row = await CreateQuery()
            .Where(book => book.BookId == id)
            .SingleOrDefaultAsync(cancellationToken);

        return row is null ? null : CreateItem(row);
    }

    private IQueryable<BookFeedProjection> CreateQuery()
    {
        return dbContext.Books
            .AsNoTracking()
            .Where(book => !string.IsNullOrEmpty(book.Title) && !string.IsNullOrEmpty(book.Author))
            .Select(book => new BookFeedProjection
            {
                BookId = book.BookId,
                Title = book.Title,
                Author = book.Author,
                GoogleBooksId = book.GoogleBooksId,
                CoverUrl = book.CoverUrl,
                ReaderCount = book.ReadingLists
                    .Select(entry => entry.UserId)
                    .Distinct()
                    .Count(),
                RatingCount = book.Reviews.Count(review => review.Rating.HasValue && review.Rating.Value >= 1 && review.Rating.Value <= 5),
                AverageRating = book.Reviews
                    .Where(review => review.Rating.HasValue && review.Rating.Value >= 1 && review.Rating.Value <= 5)
                    .Select(review => (double?)(review.Rating ?? 0))
                    .Average()
            });
    }

    private static BookFeedItem CreateItem(BookFeedProjection projection)
    {
        return new BookFeedItem(
            projection.BookId,
            projection.Title,
            projection.Author,
            projection.GoogleBooksId,
            projection.CoverUrl,
            projection.AverageRating is null
                ? null
                : Math.Round(projection.AverageRating.Value, 1, MidpointRounding.AwayFromZero),
            projection.RatingCount,
            projection.ReaderCount);
    }

    private sealed class BookFeedProjection
    {
        public int BookId { get; init; }
        public string Title { get; init; } = string.Empty;
        public string Author { get; init; } = string.Empty;
        public string GoogleBooksId { get; init; } = string.Empty;
        public string? CoverUrl { get; init; }
        public double? AverageRating { get; init; }
        public int RatingCount { get; init; }
        public int ReaderCount { get; init; }
    }
}
