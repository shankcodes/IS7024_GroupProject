using IS7024_GroupProject.Models;
using IS7024_GroupProject.Services;
using Xunit;

namespace IS7024_GroupProject.Tests.Pages;

public sealed class ReaderReviewDisplayTests
{
    [Fact]
    public void ReaderDisplayName_RemovesEmailAddress()
    {
        Assert.Equal("reader", ReaderReviewDisplayExtensions.ReaderDisplayName("reader@example.com"));
    }

    [Fact]
    public void ToSummary_IgnoresRatingsOutsideOneToFive()
    {
        ReaderRatingSummary summary = new[]
        {
            new BookReview { Rating = 5 },
            new BookReview { Rating = 1 },
            new BookReview { Rating = null },
            new BookReview { Rating = 6 }
        }.ToSummary();

        Assert.Equal(2, summary.Count);
        Assert.Equal(3m, summary.Average);
    }
}
