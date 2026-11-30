using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using IS7024_GroupProject.Data;
using IS7024_GroupProject.Models;
using IS7024_GroupProject.Services;
using IS7024_GroupProject.Services.GoogleBooks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace IS7024_GroupProject.Pages;

public sealed class BookDetailsModel : PageModel
{
    private readonly ApplicationDbContext dbContext;
    private readonly IGoogleBooksService googleBooksService;
    private readonly ReadingListStore readingListStore;

    public BookDetailsModel(
        ApplicationDbContext dbContext,
        IGoogleBooksService googleBooksService)
    {
        ArgumentNullException.ThrowIfNull(googleBooksService);

        this.dbContext = dbContext;
        this.googleBooksService = googleBooksService;
        readingListStore = new ReadingListStore(dbContext);
    }

    public Book? Book { get; private set; }

    public BookSearchItem? GoogleBook { get; private set; }

    public bool IsGoogleBook => GoogleBook is not null;

    public bool IsOnList { get; private set; }

    [BindProperty(SupportsGet = true)]
    public string? GoogleBooksId { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Query { get; set; }

    /// <summary>Where the reader opened Book Details from: "home" or "list". Used for the Back link.</summary>
    [BindProperty(SupportsGet = true)]
    public string? From { get; set; }

    /// <summary>
    /// The page the Back link returns to: "search" when a search is in progress,
    /// "list" when opened from My List, otherwise "home".
    /// </summary>
    public string BackTarget =>
        !string.IsNullOrWhiteSpace(Query) ? "search"
        : string.Equals(From, "list", StringComparison.OrdinalIgnoreCase) ? "list"
        : "home";

    public string? ErrorMessage { get; private set; }

    public bool CanRate { get; private set; }

    public decimal AverageRating { get; private set; }

    public int RatingCount { get; private set; }

    [BindProperty]
    public ReviewFormInput ReviewInput { get; set; } = new();

    /// <summary>Set by the "Edit my review" link to show the form for an existing review.</summary>
    [BindProperty(SupportsGet = true)]
    public bool Edit { get; set; }

    /// <summary>The signed-in reader's saved review, if they have rated this book.</summary>
    public BookReview? MyReview { get; private set; }

    /// <summary>True when the reader already has a saved star rating for this book.</summary>
    public bool HasMyRating => MyReview?.Rating is >= 1 and <= 5;

    /// <summary>Show the review form only for a new review, or when the reader chose to edit.</summary>
    public bool ShowReviewForm => !HasMyRating || Edit;

    /// <summary>Every reader's rated review for this book, newest first.</summary>
    public IReadOnlyList<ReviewDisplay> Reviews { get; private set; } = [];

    /// <summary>The signed-in reader's user ID, used to label their own review.</summary>
    public int? CurrentUserId { get; private set; }

    [TempData]
    public string? StatusMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(
        int id = 0,
        CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(GoogleBooksId))
        {
            await LoadGoogleBookAsync(cancellationToken);
            return Page();
        }

        await LoadAsync(id, cancellationToken);
        return Book is null ? NotFound() : Page();
    }

    public async Task<IActionResult> OnPostAddToListAsync(
        string googleBooksId,
        string title,
        string author,
        string? coverUrl,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out int userId))
        {
            return Challenge();
        }

        if (string.IsNullOrWhiteSpace(googleBooksId)
            || string.IsNullOrWhiteSpace(title)
            || string.IsNullOrWhiteSpace(author))
        {
            return RedirectToPage(new
            {
                googleBooksId,
                query = Query,
                from = From
            });
        }

        bool added = await readingListStore.AddBookAsync(
            userId,
            title.Trim(),
            author.Trim(),
            googleBooksId.Trim(),
            coverUrl,
            cancellationToken);

        StatusMessage = added
            ? "Book added to your list."
            : "This book is already on your list.";

        return RedirectToPage(new
        {
            googleBooksId = googleBooksId.Trim(),
            query = Query,
            from = From
        });
    }

    public async Task<IActionResult> OnPostSaveReviewAsync(
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out int userId))
        {
            return Challenge();
        }

        if (ReviewInput.BookId < 1)
        {
            return NotFound();
        }

        bool isFinished = await dbContext.ReadingLists
            .AsNoTracking()
            .AnyAsync(
                entry => entry.UserId == userId
                    && entry.BookId == ReviewInput.BookId
                    && entry.Status == ReadingStatus.Finished,
                cancellationToken);

        if (!isFinished)
        {
            ModelState.AddModelError(
                $"{nameof(ReviewInput)}.{nameof(ReviewInput.Rating)}",
                "Finish this book to rate it.");

            Edit = true;
            await LoadAsync(
                ReviewInput.BookId,
                cancellationToken);

            return Book is null ? NotFound() : Page();
        }

        if (ReviewInput.Rating is null or < 1 or > 5)
        {
            ModelState.AddModelError(
                $"{nameof(ReviewInput)}.{nameof(ReviewInput.Rating)}",
                "Select a rating from 1 to 5.");
        }

        if (!TryValidateModel(
            ReviewInput,
            nameof(ReviewInput)))
        {
            Edit = true;
            await LoadAsync(
                ReviewInput.BookId,
                cancellationToken);

            return Book is null ? NotFound() : Page();
        }

        BookReview? review = await dbContext.BookReviews
            .SingleOrDefaultAsync(
                item => item.UserId == userId
                    && item.BookId == ReviewInput.BookId,
                cancellationToken);

        if (review is null)
        {
            review = new BookReview
            {
                UserId = userId,
                BookId = ReviewInput.BookId
            };

            dbContext.BookReviews.Add(review);
        }

        review.Rating = ReviewInput.Rating;
        review.Summary = ReviewInput.Summary;
        review.Review = ReviewInput.Review;
        review.UpdatedAt = DateTime.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);

        StatusMessage = "Your rating and review were saved.";

        return RedirectToPage(new
        {
            id = ReviewInput.BookId,
            query = Query,
            from = From
        });
    }

    private async Task LoadGoogleBookAsync(
        CancellationToken cancellationToken)
    {
        string volumeId = GoogleBooksId!.Trim();

        // The Google Books service is a required dependency.
        GoogleBook = await googleBooksService.GetByIdAsync(
            volumeId,
            cancellationToken);

        // Preserve graceful handling of unsuccessful API responses.
        if (GoogleBook is null)
        {
            ErrorMessage =
                "We could not load that book right now. Please try again later.";

            return;
        }

        Book = await dbContext.Books
            .AsNoTracking()
            .SingleOrDefaultAsync(
                book => book.GoogleBooksId == GoogleBook.GoogleBooksId,
                cancellationToken);

        if (Book is not null)
        {
            await LoadReviewStateAsync(
                Book.BookId,
                cancellationToken);
        }

        await LoadIsOnListAsync(cancellationToken);
    }

    private async Task LoadIsOnListAsync(CancellationToken cancellationToken)
    {
        if (Book is not null && TryGetCurrentUserId(out int userId))
        {
            IsOnList = await dbContext.ReadingLists
                .AsNoTracking()
                .AnyAsync(
                    entry => entry.UserId == userId
                        && entry.BookId == Book.BookId,
                    cancellationToken);
        }
    }

    private async Task LoadAsync(
        int bookId,
        CancellationToken cancellationToken)
    {
        Book = await dbContext.Books
            .AsNoTracking()
            .SingleOrDefaultAsync(
                book => book.BookId == bookId,
                cancellationToken);

        if (Book is null)
        {
            return;
        }

        await LoadReviewStateAsync(
            bookId,
            cancellationToken);

        await LoadIsOnListAsync(cancellationToken);

        // Saved books only store title, author and cover, so fetch the full
        // description and details from Google Books. If that fails, the page
        // still shows the saved book and its reviews.
        try
        {
            GoogleBook = await googleBooksService.GetByIdAsync(
                Book.GoogleBooksId,
                cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            GoogleBook = null;
        }
    }

    private async Task LoadReviewStateAsync(
        int bookId,
        CancellationToken cancellationToken)
    {
        var ratingAggregate = await dbContext.BookReviews
            .AsNoTracking()
            .Where(review =>
                review.BookId == bookId
                && review.Rating.HasValue)
            .GroupBy(review => review.BookId)
            .Select(group => new
            {
                Count = group.Count(),
                Sum = group.Sum(review => review.Rating!.Value)
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (ratingAggregate is null)
        {
            RatingCount = 0;
            AverageRating = 0m;
        }
        else
        {
            RatingCount = ratingAggregate.Count;

            AverageRating = decimal.Round(
                (decimal)ratingAggregate.Sum / RatingCount,
                1,
                MidpointRounding.AwayFromZero);
        }

        ReviewInput.BookId = bookId;

        Reviews = await BookRatings.ForBookAsync(
            dbContext,
            bookId,
            cancellationToken);

        if (TryGetCurrentUserId(out int userId))
        {
            CurrentUserId = userId;

            CanRate = await dbContext.ReadingLists
                .AsNoTracking()
                .AnyAsync(
                    entry => entry.UserId == userId
                        && entry.BookId == bookId
                        && entry.Status == ReadingStatus.Finished,
                    cancellationToken);

            BookReview? myReview = await dbContext.BookReviews
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    review => review.UserId == userId
                        && review.BookId == bookId,
                    cancellationToken);

            MyReview = myReview;

            if (myReview is not null)
            {
                ReviewInput.Rating = myReview.Rating;
                ReviewInput.Summary = myReview.Summary;
                ReviewInput.Review = myReview.Review;
            }
        }
    }

    private bool TryGetCurrentUserId(out int userId)
    {
        userId = 0;

        return User.Identity?.IsAuthenticated == true
            && int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out userId)
            && userId > 0;
    }

    public sealed class ReviewFormInput
    {
        [Range(1, int.MaxValue)]
        public int BookId { get; set; }

        [Range(1, 5)]
        public int? Rating { get; set; }

        [StringLength(200)]
        public string? Summary { get; set; }

        [StringLength(4000)]
        public string? Review { get; set; }
    }
}