using System.Net;
using System.Runtime.CompilerServices;
using IS7024_GroupProject.Services.MetroBiz;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IS7024_GroupProject.Tests.MetroBiz;

public sealed class MetroBizServiceTests
{
    [Fact]
    public async Task GetHistoryAsync_MapsAllFieldsAndPreservesResponseOrder()
    {
        var handler = new FakeHttpMessageHandler(await LoadFixtureAsync("metrobiz-history.json"));
        using var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://partner.test/")
        };
        var service = new MetroBizService(client, NullLogger<MetroBizService>.Instance);

        var result = await service.GetHistoryAsync();

        Assert.Equal(PartnerAnalysesStatus.Success, result.Status);
        var first = Assert.Single(result.Analyses.Take(1));
        var analyses = result.Analyses.ToArray();
        Assert.Equal(2, analyses.Length);
        Assert.Equal("Downtown", first.Neighborhood);
        Assert.Equal("Riverside", analyses[1].Neighborhood);
        Assert.Equal("Cafe", first.BusinessType);
        Assert.Equal(12, first.ReportedCrimes);
        Assert.Equal(34, first.BuildingPermits);
        Assert.Equal(87.5m, first.SafetyScore);
        Assert.Equal(76.0m, first.GrowthScore);
        Assert.Equal(81.75m, first.OverallScore);
    }

    [Fact]
    public async Task GetHistoryAsync_MapsMissingNumericValueToNull()
    {
        const string responseJson = "[{\"neighborhood\":\"Downtown\",\"businessType\":\"Cafe\",\"reportedCrimes\":null,\"buildingPermits\":34,\"safetyScore\":87.5,\"growthScore\":76.0,\"overallScore\":81.75}]";
        var handler = new FakeHttpMessageHandler(responseJson);
        using var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://partner.test/")
        };
        var service = new MetroBizService(client, NullLogger<MetroBizService>.Instance);

        var result = await service.GetHistoryAsync();

        var analysis = Assert.Single(result.Analyses);
        Assert.Null(analysis.ReportedCrimes);
    }

    [Fact]
    public async Task GetHistoryAsync_ReturnsEmptyForEmptyResponse()
    {
        var handler = new FakeHttpMessageHandler(await LoadFixtureAsync("metrobiz-empty.json"));
        using var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://partner.test/")
        };
        var service = new MetroBizService(client, NullLogger<MetroBizService>.Instance);

        var result = await service.GetHistoryAsync();

        Assert.Equal(PartnerAnalysesStatus.Empty, result.Status);
        Assert.Equal("No analyses available from MetroBiz Advisor yet.", result.Message);
    }

    [Theory]
    [InlineData("http-500")]
    [InlineData("timeout")]
    [InlineData("invalid-json")]
    public async Task GetHistoryAsync_ReturnsUnavailableForPartnerFailures(string failure)
    {
        var handler = failure switch
        {
            "http-500" => new FakeHttpMessageHandler("server error", HttpStatusCode.InternalServerError),
            "timeout" => new FakeHttpMessageHandler(new TaskCanceledException("timed out")),
            "invalid-json" => new FakeHttpMessageHandler(await LoadFixtureAsync("metrobiz-invalid.json")),
            _ => throw new ArgumentOutOfRangeException(nameof(failure))
        };
        using var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://partner.test/")
        };
        var service = new MetroBizService(client, NullLogger<MetroBizService>.Instance);

        var result = await service.GetHistoryAsync();

        Assert.Equal(PartnerAnalysesStatus.Unavailable, result.Status);
        Assert.Equal("The partner service isn't available right now.", result.Message);
    }

    [Fact]
    public async Task GetHistoryAsync_UsesOnlyGetForApiHistory()
    {
        var handler = new FakeHttpMessageHandler("[]");
        using var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://partner.test/")
        };
        var service = new MetroBizService(client, NullLogger<MetroBizService>.Instance);

        await service.GetHistoryAsync();

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("/api/history", request.RequestUri?.AbsolutePath);
        Assert.DoesNotContain(handler.Requests, request => request.Method != HttpMethod.Get);
    }

    private static async Task<string> LoadFixtureAsync(
        string name,
        [CallerFilePath] string testFilePath = "")
    {
        var path = Path.Combine(Path.GetDirectoryName(testFilePath)!, "..", "Fixtures", name);
        return await File.ReadAllTextAsync(path);
    }
}
