using System.Text.Json;
using IS7024_GroupProject.Api;
using IS7024_GroupProject.Data;
using IS7024_GroupProject.Models;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace IS7024_GroupProject.Tests.Api;

public sealed class BooksEndpointsTests
{
    [Fact]
    public void BooksEndpoints_UsesAnonymousGetRoutesAndFeedCorsOnly()
    {
        var sourcePath = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "Api", "BooksEndpoints.cs");
        var source = File.ReadAllText(sourcePath);

        Assert.Contains("AllowAnonymous", source);
        Assert.Contains("RequireCors(\"PublicBooksFeed\")", source);
        Assert.Contains("MapGet(\"/api/books\"", source);
        Assert.Contains("MapGet(\"/api/books/{id:int}\"", source);
        Assert.DoesNotContain("MapPost", source);
        Assert.DoesNotContain("MapPut", source);
        Assert.DoesNotContain("MapPatch", source);
        Assert.DoesNotContain("MapDelete", source);
    }

    [Fact]
    public async Task GetBookByIdAsync_MissingBook_ReturnsNotFound()
    {
        await using var connection = await CreateConnectionAsync();
        await using var context = await CreateContextAsync(connection);
        var query = new BookFeedQuery(context);

        var result = await BooksEndpoints.GetBookByIdAsync(9999, query, CancellationToken.None);

        Assert.IsType<NotFound>(result.Result);
    }

    [Fact]
    public async Task GetBooksAsync_ReturnsOnlyThePublicWebJsonProperties()
    {
        await using var connection = await CreateConnectionAsync();
        await using var context = await CreateContextAsync(connection);
        var user = new User
        {
            Id = 1,
            UserName = "reader@example.com",
            NormalizedUserName = "READER@EXAMPLE.COM",
            Email = "reader@example.com",
            NormalizedEmail = "READER@EXAMPLE.COM",
            SecurityStamp = Guid.NewGuid().ToString()
        };
        var book = new Book
        {
            Title = "The Martian",
            Author = "Andy Weir",
            GoogleBooksId = "the-martian-handler",
            CoverUrl = "https://covers.example/martian.jpg"
        };
        context.Users.Add(user);
        context.Books.Add(book);
        context.ReadingLists.Add(new ReadingList { User = user, Book = book });
        await context.SaveChangesAsync();

        var result = await BooksEndpoints.GetBooksAsync(new BookFeedQuery(context), CancellationToken.None);
        var json = JsonSerializer.Serialize(result.Value, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        using var document = JsonDocument.Parse(json);
        var properties = document.RootElement.EnumerateArray().Single().EnumerateObject()
            .Select(property => property.Name)
            .OrderBy(name => name)
            .ToArray();

        Assert.Equal(
            ["author", "averageRating", "bookId", "coverUrl", "googleBooksId", "ratingCount", "readerCount", "title"],
            properties);
        Assert.DoesNotContain("userId", json, StringComparison.Ordinal);
        Assert.DoesNotContain("email", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("userName", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("review", json, StringComparison.OrdinalIgnoreCase);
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
