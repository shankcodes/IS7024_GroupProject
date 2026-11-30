using System.Security.Claims;
using IS7024_GroupProject.Data;
using IS7024_GroupProject.Models;
using IS7024_GroupProject.Pages;
using IS7024_GroupProject.Services;
using IS7024_GroupProject.Services.GoogleBooks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace IS7024_GroupProject.Tests.Pages;

/// <summary>Goal celebration, ratings on Home and search, the My List status message, and saved reviews on Book Details.</summary>
public sealed class DemoEnhancementTests
{
    [Fact]
    public async Task Home_GoalReached_WhenFinishedBooksMeetOrPassTheTarget()
    {
        await using var connection = await OpenAsync();
        await using var context = await CreateContextAsync(connection);
        var reader = CreateUser(1);
        context.Users.Add(reader);
        for (int index = 1; index <= 4; index++)
        {
            context.ReadingLists.Add(new ReadingList
            {
                User = reader,
                Book = CreateBook($"Finished {index}", $"finished-{index}"),
                Status = ReadingStatus.Finished,
                FinishedDate = new DateTime(DateTime.Today.Year, 1, index)
            });
        }
        context.ReadingGoals.Add(new ReadingGoal { UserId = 1, Year = DateTime.Today.Year, TargetBooks = 3 });
        await context.SaveChangesAsync();

        var model = CreateIndexModel(context, reader);
        await model.OnGetAsync(CancellationToken.None);

        Assert.True(model.GoalReached);
        Assert.Equal(1, model.BooksBeyondGoal);
        Assert.Equal(0, model.BooksToGoal);
    }

    [Fact]
    public async Task Home_GoalNotReached_ReportsBooksStillToRead()
    {
        await using var connection = await OpenAsync();
        await using var context = await CreateContextAsync(connection);
        var reader = CreateUser(1);
        context.Users.Add(reader);
        context.ReadingLists.Add(new ReadingList
        {
            User = reader,
            Book = CreateBook("Only one", "only-one"),
            Status = ReadingStatus.Finished,
            FinishedDate = new DateTime(DateTime.Today.Year, 1, 1)
        });
        context.ReadingGoals.Add(new ReadingGoal { UserId = 1, Year = DateTime.Today.Year, TargetBooks = 3 });
        await context.SaveChangesAsync();

        var model = CreateIndexModel(context, reader);
        await model.OnGetAsync(CancellationToken.None);

        Assert.False(model.GoalReached);
        Assert.Equal(2, model.BooksToGoal);
    }

    [Fact]
    public async Task Home_SearchResultsShowReaderRatingsAndIgnoreUnratedReviews()
    {
        await using var connection = await OpenAsync();
        await using var context = await CreateContextAsync(connection);
        var alex = CreateUser(1);
        var sam = CreateUser(2);
        var jo = CreateUser(3);
        var book = CreateBook("The Martian", "volume-martian");
        context.Users.AddRange(alex, sam, jo);
        context.Books.Add(book);
        context.BookReviews.AddRange(
            new BookReview { User = alex, Book = book, Rating = 5 },
            new BookReview { User = sam, Book = book, Rating = 4 },
            new BookReview { User = jo, Book = book, Rating = null, Summary = "No stars" });
        await context.SaveChangesAsync();

        var search = new FakeGoogleBooksService
        {
            Result = BookSearchResult.Success(
            [
                new BookSearchItem { GoogleBooksId = "volume-martian", Title = "The Martian", Author = "Andy Weir", Isbn13 = "9780804139021" },
                new BookSearchItem { GoogleBooksId = "volume-unsaved", Title = "Unsaved", Author = "Someone", Isbn13 = "9780000000001" }
            ])
        };
        var model = CreateIndexModel(context, null, search);
        model.Query = "Martian";

        await model.OnGetAsync(CancellationToken.None);

        BookRatingSummary rated = model.GetSearchRating("volume-martian");
        Assert.Equal(2, rated.Count);
        Assert.Equal(4.5m, rated.Average);
        Assert.Equal(0, model.GetSearchRating("volume-unsaved").Count);
    }

    [Fact]
    public async Task Home_RecentReviewsHideReaderEmailAddresses()
    {
        await using var connection = await OpenAsync();
        await using var context = await CreateContextAsync(connection);
        var reader = CreateUser(1);
        var book = CreateBook("Dune", "volume-dune");
        context.Users.Add(reader);
        context.Books.Add(book);
        context.BookReviews.Add(new BookReview { User = reader, Book = book, Rating = 5, Summary = "Loved it" });
        await context.SaveChangesAsync();

        var model = CreateIndexModel(context, null);
        await model.OnGetAsync(CancellationToken.None);

        ReviewDisplay review = Assert.Single(model.RecentReviews);
        Assert.Equal("Dune", review.BookTitle);
        Assert.Equal("reader1", BookRatings.DisplayName(review.ReaderName));
    }

    [Fact]
    public async Task MyList_FinishingTheGoalBookShowsGoalReachedMessage()
    {
        await using var connection = await OpenAsync();
        await using var context = await CreateContextAsync(connection);
        var reader = CreateUser(1);
        var entry = new ReadingList { User = reader, Book = CreateBook("Last one", "last-one"), Status = ReadingStatus.Reading };
        context.Users.Add(reader);
        context.ReadingLists.Add(entry);
        context.ReadingGoals.Add(new ReadingGoal { UserId = 1, Year = DateTime.Today.Year, TargetBooks = 1 });
        await context.SaveChangesAsync();

        var model = CreateReadingListModel(context, reader);
        model.StatusInput = new ReadingListModel.StatusFormInput
        {
            ReadingListId = entry.ReadingListId,
            Status = ReadingStatus.Finished
        };

        await model.OnPostUpdateStatusAsync(CancellationToken.None);

        Assert.Contains("Goal reached", model.StatusMessage);
    }

    [Fact]
    public async Task BookDetails_SavedBookLoadsDescriptionFromGoogleBooks()
    {
        await using var connection = await OpenAsync();
        await using var context = await CreateContextAsync(connection);
        var reader = CreateUser(1);
        var book = CreateBook("Mission: Impossible", "volume-mi");
        context.Users.Add(reader);
        context.ReadingLists.Add(new ReadingList { User = reader, Book = book, Status = ReadingStatus.Finished, FinishedDate = DateTime.Today });
        await context.SaveChangesAsync();

        var google = new FakeGoogleBooksService
        {
            Detail = new BookSearchItem { GoogleBooksId = "volume-mi", Title = "Mission: Impossible", Author = "Peter Barsocchini", Description = "A spy story." }
        };
        var model = CreateBookDetailsModel(context, reader, google);

        await model.OnGetAsync(book.BookId, CancellationToken.None);

        Assert.Equal("volume-mi", google.LastVolumeId);
        Assert.Equal("A spy story.", model.GoogleBook!.Description);
        Assert.True(model.IsOnList);
    }

    [Fact]
    public async Task BookDetails_SavedRatingShowsReviewsInsteadOfTheFormUntilEdit()
    {
        await using var connection = await OpenAsync();
        await using var context = await CreateContextAsync(connection);
        var reader = CreateUser(1);
        var other = CreateUser(2);
        var book = CreateBook("The Hobbit", "volume-hobbit");
        context.Users.AddRange(reader, other);
        context.Books.Add(book);
        context.ReadingLists.Add(new ReadingList { User = reader, Book = book, Status = ReadingStatus.Finished, FinishedDate = DateTime.Today });
        context.BookReviews.AddRange(
            new BookReview { User = reader, Book = book, Rating = 5, Summary = "Awesome read" },
            new BookReview { User = other, Book = book, Rating = 3, Summary = "Fine" });
        await context.SaveChangesAsync();

        var model = CreateBookDetailsModel(context, reader, new FakeGoogleBooksService());
        await model.OnGetAsync(book.BookId, CancellationToken.None);

        Assert.True(model.HasMyRating);
        Assert.False(model.ShowReviewForm);
        Assert.Equal(2, model.Reviews.Count);
        Assert.Contains(model.Reviews, review => review.UserId == 1 && review.Summary == "Awesome read");
        Assert.Equal(1, model.CurrentUserId);

        var editModel = CreateBookDetailsModel(context, reader, new FakeGoogleBooksService());
        editModel.Edit = true;
        await editModel.OnGetAsync(book.BookId, CancellationToken.None);

        Assert.True(editModel.ShowReviewForm);
        Assert.Equal(5, editModel.ReviewInput.Rating);
    }

    [Fact]
    public async Task BookDetails_BackLinkFollowsWhereTheReaderCameFrom()
    {
        await using var connection = await OpenAsync();
        await using var context = await CreateContextAsync(connection);
        var reader = CreateUser(1);
        var book = CreateBook("Dune", "volume-dune-back");
        context.Users.Add(reader);
        context.ReadingLists.Add(new ReadingList { User = reader, Book = book, Status = ReadingStatus.Reading });
        await context.SaveChangesAsync();

        // On the reader's list, but opened from Home: Back goes Home, not to My List.
        var fromHome = CreateBookDetailsModel(context, reader, new FakeGoogleBooksService());
        fromHome.From = "home";
        await fromHome.OnGetAsync(book.BookId, CancellationToken.None);
        Assert.True(fromHome.IsOnList);
        Assert.Equal("home", fromHome.BackTarget);

        var fromList = CreateBookDetailsModel(context, reader, new FakeGoogleBooksService());
        fromList.From = "list";
        await fromList.OnGetAsync(book.BookId, CancellationToken.None);
        Assert.Equal("list", fromList.BackTarget);

        var noSource = CreateBookDetailsModel(context, reader, new FakeGoogleBooksService());
        await noSource.OnGetAsync(book.BookId, CancellationToken.None);
        Assert.Equal("home", noSource.BackTarget);

        var fromSearch = CreateBookDetailsModel(context, reader, new FakeGoogleBooksService());
        fromSearch.From = "list";
        fromSearch.Query = "Dune";
        await fromSearch.OnGetAsync(book.BookId, CancellationToken.None);
        Assert.Equal("search", fromSearch.BackTarget);
    }

    [Fact]
    public void DisplayName_NeverShowsTheEmailDomain()
    {
        Assert.Equal("sashaank", BookRatings.DisplayName("sashaank@example.com"));
        Assert.Equal("bookworm", BookRatings.DisplayName("bookworm"));
        Assert.Equal("A BookNest reader", BookRatings.DisplayName(null));
    }

    private static IndexModel CreateIndexModel(ApplicationDbContext context, User? reader, IGoogleBooksService? google = null)
    {
        var model = new IndexModel(context, google ?? new FakeGoogleBooksService());
        model.PageContext = CreatePageContext(reader);
        return model;
    }

    private static BookDetailsModel CreateBookDetailsModel(ApplicationDbContext context, User reader, IGoogleBooksService google)
    {
        var model = new BookDetailsModel(context, google);
        model.PageContext = CreatePageContext(reader);
        return model;
    }

    private static ReadingListModel CreateReadingListModel(ApplicationDbContext context, User reader)
    {
        var userManager = new UserManager<User>(
            new UserStore<User, IdentityRole<int>, ApplicationDbContext, int>(context),
            Options.Create(new IdentityOptions()),
            new PasswordHasher<User>(),
            [new UserValidator<User>()],
            [new PasswordValidator<User>()],
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            new ServiceCollection().BuildServiceProvider(),
            NullLogger<UserManager<User>>.Instance);
        var model = new ReadingListModel(userManager, new ReadingListStore(context));
        model.PageContext = CreatePageContext(reader);
        return model;
    }

    private static PageContext CreatePageContext(User? reader)
    {
        var principal = reader is null
            ? new ClaimsPrincipal(new ClaimsIdentity())
            : new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, reader.Id.ToString())],
                authenticationType: "Test"));
        var services = new ServiceCollection()
            .AddLogging()
            .AddMvcCore()
            .AddDataAnnotations()
            .Services
            .BuildServiceProvider();
        var pageContext = new PageContext
        {
            HttpContext = new DefaultHttpContext { RequestServices = services, User = principal }
        };
        pageContext.ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), pageContext.ModelState);
        return pageContext;
    }

    private static Book CreateBook(string title, string googleBooksId) => new()
    {
        Title = title,
        Author = "Test Author",
        GoogleBooksId = googleBooksId
    };

    private static User CreateUser(int id) => new()
    {
        Id = id,
        UserName = $"reader{id}@example.com",
        NormalizedUserName = $"READER{id}@EXAMPLE.COM",
        Email = $"reader{id}@example.com",
        NormalizedEmail = $"READER{id}@EXAMPLE.COM",
        SecurityStamp = Guid.NewGuid().ToString()
    };

    private static async Task<SqliteConnection> OpenAsync()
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

    private sealed class FakeGoogleBooksService : IGoogleBooksService
    {
        public BookSearchResult Result { get; init; } = BookSearchResult.NoResults();

        public BookSearchItem? Detail { get; init; }

        public string? LastVolumeId { get; private set; }

        public Task<BookSearchResult> SearchAsync(string? query, CancellationToken cancellationToken = default) =>
            Task.FromResult(Result);

        public Task<BookSearchItem?> GetByIdAsync(string? volumeId, CancellationToken cancellationToken = default)
        {
            LastVolumeId = volumeId;
            return Task.FromResult(Detail);
        }
    }
}
