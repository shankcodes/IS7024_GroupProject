using IS7024_GroupProject.Models;

namespace IS7024_GroupProject.Services;

public sealed class ReaderRatingSummary
{
    public decimal Average { get; init; }

    public int Count { get; init; }
}

public sealed class ReaderReviewDisplay
{
    public required string BookTitle { get; init; }

    public required string ReaderName { get; init; }

    public required int Rating { get; init; }

    public DateTime Date { get; init; }

    public string? Summary { get; init; }

    public string? Comment { get; init; }
}

public static class ReaderReviewDisplayExtensions
{
    public static string ReaderDisplayName(string? userName)
    {
        if (string.IsNullOrWhiteSpace(userName))
        {
            return "Reader";
        }

        return userName.Split('@', 2)[0];
    }

    public static IQueryable<BookReview> ValidRatings(this IQueryable<BookReview> reviews) =>
        reviews.Where(review => review.Rating >= 1 && review.Rating <= 5);

    public static ReaderRatingSummary ToSummary(this IEnumerable<BookReview> reviews)
    {
        int[] ratings = reviews
            .Where(review => review.Rating is >= 1 and <= 5)
            .Select(review => review.Rating!.Value)
            .ToArray();

        return ratings.Length == 0
            ? new ReaderRatingSummary()
            : new ReaderRatingSummary
            {
                Count = ratings.Length,
                Average = decimal.Round(
                    (decimal)ratings.Sum() / ratings.Length,
                    1,
                    MidpointRounding.AwayFromZero)
            };
    }

    public static string Stars(int rating) =>
        new string('★', Math.Clamp(rating, 0, 5)) + new string('☆', Math.Clamp(5 - rating, 0, 5));
}
