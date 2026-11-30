using Microsoft.AspNetCore.Http.HttpResults;

namespace IS7024_GroupProject.Api;

public static class BooksEndpoints
{
    public static async Task<Ok<IReadOnlyList<BookFeedItem>>> GetBooksAsync(
        BookFeedQuery query,
        CancellationToken cancellationToken)
    {
        var books = await query.GetAllAsync(cancellationToken);
        return TypedResults.Ok(books);
    }

    public static async Task<Results<Ok<BookFeedItem>, NotFound>> GetBookByIdAsync(
        int id,
        BookFeedQuery query,
        CancellationToken cancellationToken)
    {
        var book = await query.GetByIdAsync(id, cancellationToken);
        return book is null
            ? TypedResults.NotFound()
            : TypedResults.Ok(book);
    }

    public static IEndpointRouteBuilder MapBooksFeed(this WebApplication app)
    {
        app.MapGet("/api/books", GetBooksAsync)
            .AllowAnonymous()
            .RequireCors("PublicBooksFeed");

        app.MapGet("/api/books/{id:int}", GetBookByIdAsync)
            .AllowAnonymous()
            .RequireCors("PublicBooksFeed");

        return app;
    }
}
