using System.Reflection;
using IS7024_GroupProject.Api;
using Xunit;

namespace IS7024_GroupProject.Tests.Api;

public sealed class BookFeedContractTests
{
    [Fact]
    public void BookFeedItem_ExposesExactlyThePublicFeedProperties()
    {
        var propertyNames = typeof(BookFeedItem)
            .GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .Select(property => property.Name)
            .OrderBy(name => name)
            .ToArray();

        Assert.Equal(
            ["Author", "AverageRating", "BookId", "CoverUrl", "GoogleBooksId", "RatingCount", "ReaderCount", "Title"],
            propertyNames);
    }
}
