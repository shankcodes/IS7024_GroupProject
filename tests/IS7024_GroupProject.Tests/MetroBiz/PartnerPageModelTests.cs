using IS7024_GroupProject.Pages;
using IS7024_GroupProject.Services.MetroBiz;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IS7024_GroupProject.Tests.MetroBiz;

public sealed class PartnerPageModelTests
{
    [Theory]
    [InlineData(48.5, "48.5")]
    [InlineData(87, "87.0")]
    public void FormatScore_UsesOneInvariantDecimal(decimal value, string expected)
    {
        Assert.Equal(expected, PartnerModel.FormatScore(value));
    }

    [Fact]
    public void FormatScore_Null_UsesEmDash() => Assert.Equal("—", PartnerModel.FormatScore(null));

    [Fact]
    public void FormatCount_FormatsWholeNumber() => Assert.Equal("412", PartnerModel.FormatCount(412));

    [Fact]
    public void FormatCount_Null_UsesEmDash() => Assert.Equal("—", PartnerModel.FormatCount(null));

    [Fact]
    public async Task OnGetAsync_ExposesAnalysesInServiceOrder()
    {
        var expected = new[]
        {
            new MetroBizAnalysisDto { Neighborhood = "First" },
            new MetroBizAnalysisDto { Neighborhood = "Second" }
        };
        var model = new PartnerModel(new FakeMetroBizService(PartnerAnalysesResult.Success(expected)));

        var result = await model.OnGetAsync(CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.Equal(["First", "Second"], model.Analyses.Select(item => item.Neighborhood));
    }

    [Fact]
    public void PartnerPage_ContainsSevenRequiredColumnHeaders()
    {
        var page = File.ReadAllText(FindPagePath());
        var expectedHeaders = new[]
        {
            "Neighborhood",
            "Business type",
            "Reported crimes",
            "Building permits",
            "Safety score",
            "Growth score",
            "Overall score"
        };

        Assert.Equal(7, CountOccurrences(page, "<th scope=\"col\">"));
        foreach (var header in expectedHeaders)
        {
            Assert.Contains($"<th scope=\"col\">{header}</th>", page);
        }
    }

    [Theory]
    [InlineData(PartnerAnalysesStatus.Empty, "No analyses available from MetroBiz Advisor yet.")]
    [InlineData(PartnerAnalysesStatus.Unavailable, "The partner service isn't available right now.")]
    public async Task OnGetAsync_ExposesExactStateMessage(PartnerAnalysesStatus status, string message)
    {
        var result = status == PartnerAnalysesStatus.Empty
            ? PartnerAnalysesResult.Empty()
            : PartnerAnalysesResult.Unavailable();
        var model = new PartnerModel(new FakeMetroBizService(result));

        var actionResult = await model.OnGetAsync(CancellationToken.None);

        Assert.IsType<PageResult>(actionResult);
        Assert.Equal(message, model.Message);
    }

    [Fact]
    public async Task OnGetAsync_UnavailableResult_ReturnsPageResultWithoutThrowing()
    {
        var model = new PartnerModel(new FakeMetroBizService(PartnerAnalysesResult.Unavailable()));

        var result = await model.OnGetAsync(CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.Equal("The partner service isn't available right now.", model.Message);
    }

    [Fact]
    public async Task OnGetAsync_AllowsAnonymousAccessWithoutAuthorizeAttribute()
    {
        Assert.Null(typeof(PartnerModel).GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true).SingleOrDefault());
        var analyses = new[] { new MetroBizAnalysisDto { Neighborhood = "Anonymous" } };
        var model = new PartnerModel(new FakeMetroBizService(PartnerAnalysesResult.Success(analyses)))
        {
            PageContext = new PageContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity())
                }
            }
        };

        var result = await model.OnGetAsync(CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.Equal("Anonymous", Assert.Single(model.Analyses).Neighborhood);
    }

    [Fact]
    public async Task OnGetAsync_UnexpectedServiceException_ReturnsPageResultWithoutThrowing()
    {
        var model = new PartnerModel(new ThrowingMetroBizService());

        var result = await model.OnGetAsync(CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.Equal("The partner service isn't available right now.", model.Message);
    }

    private static int CountOccurrences(string text, string value) =>
        text.Split(value, StringSplitOptions.None).Length - 1;

    private static string FindPagePath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Pages", "Partner.cshtml")))
        {
            directory = directory.Parent;
        }

        return directory is null
            ? throw new FileNotFoundException("Could not locate the Partner Razor page.")
            : Path.Combine(directory.FullName, "Pages", "Partner.cshtml");
    }

    private sealed class FakeMetroBizService(PartnerAnalysesResult result) : IMetroBizService
    {
        public Task<PartnerAnalysesResult> GetHistoryAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(result);
    }

    private sealed class ThrowingMetroBizService : IMetroBizService
    {
        public Task<PartnerAnalysesResult> GetHistoryAsync(CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("unexpected test failure");
    }
}
