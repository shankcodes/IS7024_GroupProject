using IS7024_GroupProject.Data;
using IS7024_GroupProject.Models;
using Microsoft.EntityFrameworkCore;

namespace IS7024_GroupProject.Services;

/// <summary>Average star rating and number of ratings for one book.</summary>
public sealed record BookRatingSummary(decimal Average, int Count)
{
    /// <summary>Used when a book has no ratings, so views never receive a null model.</summary>
    public static BookRatingSummary None { get; } = new(0m, 0);

    /// <summary>Average rounded to the nearest whole star, for drawing filled stars.</summary>
    public int RoundedStars => (int)decimal.Round(Average, 0, MidpointRounding.AwayFromZero);

    public string AverageText => Average.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);

    public string CountText => Count == 1 ? "1 rating" : $"{Count} ratings";
}

/// <summary>A reader's saved review, shaped for display.</summary>
public sealed record ReviewDisplay(
    int UserId,
    int BookId,
    string BookTitle,
    string? CoverUrl,
    string ReaderName,
    int Rating,
    string? Summary,
    string? Review,
    DateTime ReviewedAt);

/// <summary>Read-only queries for showing ratings and reviews across pages.</summary>
public static class BookRatings
{
    /// <summary>Rating summaries keyed by BookId. Only reviews with a 1–5 rating count.</summary>
    public static async Task<IReadOnlyDictionary<int, BookRatingSummary>> ForBookIdsAsync(
        ApplicationDbContext dbContext,
        IEnumerable<int> bookIds,
        CancellationToken cancellationToken)
    {
        int[] ids = bookIds.Distinct().ToArray();

        if (ids.Length == 0)
        {
            return new Dictionary<int, BookRatingSummary>();
        }

        var rows = await dbContext.BookReviews
            .AsNoTracking()
            .Where(review => ids.Contains(review.BookId)
                && review.Rating >= 1
                && review.Rating <= 5)
            .GroupBy(review => review.BookId)
            .Select(group => new
            {
                BookId = group.Key,
                Count = group.Count(),
                Sum = group.Sum(review => review.Rating!.Value)
            })
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(
            row => row.BookId,
            row => new BookRatingSummary(Round(row.Sum, row.Count), row.Count));
    }

    /// <summary>Rating summaries keyed by Google Books volume ID, for search results.</summary>
    public static async Task<IReadOnlyDictionary<string, BookRatingSummary>> ForGoogleBooksIdsAsync(
        ApplicationDbContext dbContext,
        IEnumerable<string> googleBooksIds,
        CancellationToken cancellationToken)
    {
        string[] ids = googleBooksIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (ids.Length == 0)
        {
            return new Dictionary<string, BookRatingSummary>(StringComparer.Ordinal);
        }

        var books = await dbContext.Books
            .AsNoTracking()
            .Where(book => ids.Contains(book.GoogleBooksId))
            .Select(book => new { book.BookId, book.GoogleBooksId })
            .ToListAsync(cancellationToken);

        IReadOnlyDictionary<int, BookRatingSummary> byBookId = await ForBookIdsAsync(
            dbContext,
            books.Select(book => book.BookId),
            cancellationToken);

        var result = new Dictionary<string, BookRatingSummary>(StringComparer.Ordinal);

        foreach (var book in books)
        {
            if (byBookId.TryGetValue(book.BookId, out BookRatingSummary? summary))
            {
                result[book.GoogleBooksId] = summary;
            }
        }

        return result;
    }

    /// <summary>Rated reviews for one book, newest first, with the reviewer's display name.</summary>
    public static async Task<IReadOnlyList<ReviewDisplay>> ForBookAsync(
        ApplicationDbContext dbContext,
        int bookId,
        CancellationToken cancellationToken) =>
        await RatedReviews(dbContext)
            .Where(review => review.BookId == bookId)
            .Select(Project())
            .ToListAsync(cancellationToken);

    /// <summary>The most recent rated reviews across all books, for the Home page.</summary>
    public static async Task<IReadOnlyList<ReviewDisplay>> RecentAsync(
        ApplicationDbContext dbContext,
        int take,
        CancellationToken cancellationToken) =>
        await RatedReviews(dbContext)
            .Take(take)
            .Select(Project())
            .ToListAsync(cancellationToken);

    /// <summary>Shows only the part of a user name before "@", so email addresses are never displayed.</summary>
    public static string DisplayName(string? userName)
    {
        if (string.IsNullOrWhiteSpace(userName))
        {
            return "A BookNest reader";
        }

        int at = userName.IndexOf('@');
        return at > 0 ? userName[..at] : userName;
    }

    private static IQueryable<BookReview> RatedReviews(ApplicationDbContext dbContext) =>
        dbContext.BookReviews
            .AsNoTracking()
            .Where(review => review.Rating >= 1 && review.Rating <= 5)
            .OrderByDescending(review => review.UpdatedAt ?? review.CreatedAt)
            .ThenByDescending(review => review.BookReviewId);

    private static System.Linq.Expressions.Expression<Func<BookReview, ReviewDisplay>> Project() =>
        review => new ReviewDisplay(
            review.UserId,
            review.BookId,
            review.Book.Title,
            review.Book.CoverUrl,
            review.User.UserName ?? string.Empty,
            review.Rating!.Value,
            review.Summary,
            review.Review,
            review.UpdatedAt ?? review.CreatedAt);

    private static decimal Round(int sum, int count) =>
        decimal.Round((decimal)sum / count, 1, MidpointRounding.AwayFromZero);
}
