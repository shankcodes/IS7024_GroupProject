using IS7024_GroupProject.Api;
using IS7024_GroupProject.Data;
using IS7024_GroupProject.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace IS7024_GroupProject.Tests.Api;

public sealed class BookFeedQueryTests
{
    [Fact]
    public async Task GetAllAsync_TheMartianOnThreeListsWithRatings_ReturnsExpectedAggregates()
    {
        await using var connection = await CreateConnectionAsync();
        await using var context = await CreateContextAsync(connection);
        var book = await SeedBookAsync(context, "The Martian", "Andy Weir", "the-martian", 1, 2, 3);
        await SeedReviewAsync(context, book.BookId, 1, 4);
        await SeedReviewAsync(context, book.BookId, 2, 5);

        var item = Assert.Single(await new BookFeedQuery(context).GetAllAsync());

        Assert.Equal(3, item.ReaderCount);
        Assert.Equal(2, item.RatingCount);
        Assert.Equal(4.5, item.AverageRating);
    }

    [Fact]
    public async Task GetAllAsync_OrdersByReaderCountThenTitle()
    {
        await using var connection = await CreateConnectionAsync();
        await using var context = await CreateContextAsync(connection);
        await SeedBookAsync(context, "Zeta", "Author", "zeta", 1, 2);
        await SeedBookAsync(context, "Alpha", "Author", "alpha", 3, 4);
        await SeedBookAsync(context, "Beta", "Author", "beta", 5, 6);

        var items = await new BookFeedQuery(context).GetAllAsync();

        Assert.Equal(["Alpha", "Beta", "Zeta"], items.Select(item => item.Title).ToArray());
    }

    [Fact]
    public async Task GetAllAsync_OrdersSameTitleAndReaderCountByBookId()
    {
        await using var connection = await CreateConnectionAsync();
        await using var context = await CreateContextAsync(connection);
        var firstBook = await SeedBookAsync(context, "Same Title", "Author", "same-title-first", 1);
        var secondBook = await SeedBookAsync(context, "Same Title", "Author", "same-title-second", 2);

        var items = await new BookFeedQuery(context).GetAllAsync();

        Assert.Equal([firstBook.BookId, secondBook.BookId], items.Select(item => item.BookId).ToArray());
    }

    [Fact]
    public async Task GetAllAsync_RoundsFourFourFiveToFourPointThree()
    {
        await using var connection = await CreateConnectionAsync();
        await using var context = await CreateContextAsync(connection);
        var book = await SeedBookAsync(context, "The Martian", "Andy Weir", "rounding-book", 1);
        await SeedReviewAsync(context, book.BookId, 1, 4);
        await SeedReviewAsync(context, book.BookId, 2, 4);
        await SeedReviewAsync(context, book.BookId, 3, 5);
        await EnsureUsersAsync(context, 2, 3);

        var item = Assert.Single(await new BookFeedQuery(context).GetAllAsync());

        Assert.Equal(4.3, item.AverageRating);
    }

    [Fact]
    public async Task GetAllAsync_IgnoresUnratedReviews()
    {
        await using var connection = await CreateConnectionAsync();
        await using var context = await CreateContextAsync(connection);
        var book = await SeedBookAsync(context, "The Martian", "Andy Weir", "unrated-book", 1);
        await SeedReviewAsync(context, book.BookId, 1, 4);
        await SeedReviewAsync(context, book.BookId, 2, null);
        await EnsureUsersAsync(context, 2);

        var item = Assert.Single(await new BookFeedQuery(context).GetAllAsync());

        Assert.Equal(1, item.RatingCount);
        Assert.Equal(4.0, item.AverageRating);
    }

    [Fact]
    public async Task GetAllAsync_BookOnListWithNoRatings_ReturnsNullAverageAndZeroCount()
    {
        await using var connection = await CreateConnectionAsync();
        await using var context = await CreateContextAsync(connection);
        await SeedBookAsync(context, "No Ratings", "Author", "no-ratings", 1);

        var item = Assert.Single(await new BookFeedQuery(context).GetAllAsync());

        Assert.Null(item.AverageRating);
        Assert.Equal(0, item.RatingCount);
    }

    [Fact]
    public async Task GetAllAsync_ExcludesUnlistedBook_ButGetByIdAsyncReturnsItWithZeroReaders()
    {
        await using var connection = await CreateConnectionAsync();
        await using var context = await CreateContextAsync(connection);
        var listedBook = await SeedBookAsync(context, "Listed", "Author", "listed", 1);
        var unlistedBook = await SeedBookAsync(context, "Unlisted", "Author", "unlisted");

        var query = new BookFeedQuery(context);
        var all = await query.GetAllAsync();
        var detail = await query.GetByIdAsync(unlistedBook.BookId);

        Assert.Equal(listedBook.BookId, Assert.Single(all).BookId);
        Assert.NotNull(detail);
        Assert.Equal(0, detail.ReaderCount);
    }

    [Fact]
    public async Task GetByIdAsync_MissingBook_ReturnsNull()
    {
        await using var connection = await CreateConnectionAsync();
        await using var context = await CreateContextAsync(connection);
        var query = new BookFeedQuery(context);

        Assert.Null(await query.GetByIdAsync(9999));
    }

    private static async Task<Book> SeedBookAsync(ApplicationDbContext context, string title, string author, string googleBooksId, params int[] readerIds)
    {
        var book = new Book { Title = title, Author = author, GoogleBooksId = googleBooksId };
        context.Books.Add(book);
        await EnsureUsersAsync(context, readerIds);
        foreach (var readerId in readerIds)
        {
            context.ReadingLists.Add(new ReadingList { Book = book, UserId = readerId });
        }

        await context.SaveChangesAsync();
        return book;
    }

    private static async Task SeedReviewAsync(ApplicationDbContext context, int bookId, int userId, int? rating)
    {
        await EnsureUsersAsync(context, userId);
        context.BookReviews.Add(new BookReview { BookId = bookId, UserId = userId, Rating = rating });
        await context.SaveChangesAsync();
    }

    private static async Task EnsureUsersAsync(ApplicationDbContext context, params int[] userIds)
    {
        var existingIds = await context.Users
            .Where(user => userIds.Contains(user.Id))
            .Select(user => user.Id)
            .ToListAsync();
        foreach (var userId in userIds.Except(existingIds))
        {
            context.Users.Add(new User
            {
                Id = userId,
                UserName = $"reader{userId}@example.com",
                NormalizedUserName = $"READER{userId}@EXAMPLE.COM",
                Email = $"reader{userId}@example.com",
                NormalizedEmail = $"READER{userId}@EXAMPLE.COM",
                SecurityStamp = Guid.NewGuid().ToString()
            });
        }

        await context.SaveChangesAsync();
    }

    private static async Task<SqliteConnection> CreateConnectionAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        return connection;
    }

    private static async Task<ApplicationDbContext> CreateContextAsync(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;
        var context = new ApplicationDbContext(options);
        await context.Database.EnsureCreatedAsync();
        return context;
    }
}
