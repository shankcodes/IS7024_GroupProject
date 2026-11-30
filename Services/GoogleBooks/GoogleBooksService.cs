using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net;
using System.Text.RegularExpressions;

namespace IS7024_GroupProject.Services.GoogleBooks;

// Talks to the Google Books API v1 and turns its JSON into BookSearchItem objects.
// Registered as a "typed HttpClient" in Program.cs, so the HttpClient we get here
// already has its BaseAddress (https://www.googleapis.com/books/v1/) and Timeout set.
public class GoogleBooksService : IGoogleBooksService
{
    // Shown when neither Google Books nor Open Library has a cover.
    public const string PlaceholderCoverUrl = "/images/no-cover.svg";
    public const string OpenLibraryCoverUrlFormat = "https://covers.openlibrary.org/b/isbn/{0}-M.jpg?default=false";

    private readonly HttpClient _httpClient;
    private readonly GoogleBooksOptions _options;
    private readonly ILogger<GoogleBooksService> _logger;

    public GoogleBooksService(
        HttpClient httpClient,
        IOptions<GoogleBooksOptions> options,
        ILogger<GoogleBooksService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<BookSearchResult> SearchAsync(
        string? query,
        CancellationToken cancellationToken = default)
    {
        // Empty or whitespace search: do not call the API.
        if (string.IsNullOrWhiteSpace(query))
        {
            return BookSearchResult.EmptyQuery();
        }

        string requestUrl = BuildRequestUrl(query.Trim());

        GoogleBooksResponse? response;

        try
        {
            using HttpResponseMessage httpResponse =
                await _httpClient.GetAsync(requestUrl, cancellationToken);

            if (!httpResponse.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Google Books returned {StatusCode} for query '{Query}'.",
                    (int)httpResponse.StatusCode, query);

                return BookSearchResult.ServiceUnavailable();
            }

            response = await httpResponse.Content
                .ReadFromJsonAsync<GoogleBooksResponse>(cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Could not reach Google Books.");
            return BookSearchResult.ServiceUnavailable();
        }
        catch (TaskCanceledException ex)
            when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Google Books timed out.");
            return BookSearchResult.ServiceUnavailable();
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(
                ex, "Google Books returned JSON we could not read.");

            return BookSearchResult.ServiceUnavailable();
        }

        // "items" is missing when nothing matches.
        if (response?.Items == null || response.Items.Count == 0)
        {
            return BookSearchResult.NoResults();
        }

        var books = new List<BookSearchItem>();

        foreach (GoogleBooksVolume volume in response.Items)
        {
            BookSearchItem? book = MapToSearchItem(volume);

            if (book != null)
            {
                books.Add(book);
            }
        }

        return books.Count > 0
            ? BookSearchResult.Success(books)
            : BookSearchResult.NoResults();
    }

    public async Task<BookSearchItem?> GetByIdAsync(
        string? volumeId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(volumeId))
        {
            return null;
        }

        string normalizedVolumeId = volumeId.Trim();
        string requestUrl = $"volumes/{Uri.EscapeDataString(normalizedVolumeId)}";
        if (!string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            requestUrl += $"?key={Uri.EscapeDataString(_options.ApiKey)}";
        }

        try
        {
            using HttpResponseMessage httpResponse = await _httpClient.GetAsync(requestUrl, cancellationToken);

            if (!httpResponse.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Google Books volume lookup returned {StatusCode} for volume ID '{VolumeId}'.",
                    (int)httpResponse.StatusCode,
                    normalizedVolumeId);
                return null;
            }

            GoogleBooksVolume? volume = await httpResponse.Content.ReadFromJsonAsync<GoogleBooksVolume>(cancellationToken);
            return volume is null ? null : MapToDetailItem(volume);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Could not retrieve Google Books volume '{VolumeId}'.", normalizedVolumeId);
            return null;
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Google Books volume lookup timed out for '{VolumeId}'.", normalizedVolumeId);
            return null;
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Google Books returned invalid JSON for volume '{VolumeId}'.", normalizedVolumeId);
            return null;
        }
    }

    // Example result: volumes?q=Andy%20Weir&printType=books&maxResults=20&key=YOUR_KEY
    private string BuildRequestUrl(string query)
    {
        // Searches both titles and authors.
        string url = $"volumes?q={Uri.EscapeDataString(query)}"
                   + "&printType=books"
                   + $"&maxResults={Math.Clamp(_options.MaxResults, 1, 40)}";

        // The API key comes from user secrets or configuration.
        if (!string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            url += $"&key={Uri.EscapeDataString(_options.ApiKey)}";
        }

        return url;
    }

    // Convert Google Books HTML descriptions into readable plain text.
    // Preserve paragraph and line breaks and decode HTML entities.
    private static string? ToPlainText(string? html) =>
        string.IsNullOrWhiteSpace(html)
            ? html
            : WebUtility.HtmlDecode(Regex.Replace(
                Regex.Replace(
                    html,
                    @"<br\s*/?>|</p>",
                    "\n",
                    RegexOptions.IgnoreCase),
                "<[^>]+>",
                string.Empty)).Trim();

    // Turns one Google Books volume into a BookSearchItem.
    // Returns null if the volume has no ID, title, or ISBN.
    public static BookSearchItem? MapToSearchItem(GoogleBooksVolume volume)
    {
        GoogleBooksVolumeInfo? info = volume.VolumeInfo;

        if (string.IsNullOrWhiteSpace(volume.Id)
            || info == null
            || string.IsNullOrWhiteSpace(info.Title))
        {
            return null;
        }

        string? isbn = PickIsbn(info.IndustryIdentifiers);

        if (isbn == null)
        {
            return null;
        }

        return new BookSearchItem
        {
            Isbn13 = isbn,
            Title = info.Title.Trim(),
            Author = info.Authors is { Count: > 0 } ? string.Join(", ", info.Authors) : "Unknown author",
            Description = info.Description,
            PublishedDate = info.PublishedDate,
            Categories = info.Categories ?? [],
            PageCount = info.PageCount,
            CoverUrl = PickCoverUrl(info.ImageLinks, isbn),
            GoogleBooksId = volume.Id.Trim()
        };
    }

    private static BookSearchItem? MapToDetailItem(GoogleBooksVolume volume)
    {
        GoogleBooksVolumeInfo? info = volume.VolumeInfo;
        if (string.IsNullOrWhiteSpace(volume.Id) || info == null || string.IsNullOrWhiteSpace(info.Title))
        {
            return null;
        }

        string? isbn = PickIsbn(info.IndustryIdentifiers);
        return new BookSearchItem
        {
            Isbn13 = isbn ?? string.Empty,
            Title = info.Title.Trim(),
            Author = info.Authors is { Count: > 0 } ? string.Join(", ", info.Authors) : "Unknown author",
            Description = info.Description,
            PublishedDate = info.PublishedDate,
            Categories = info.Categories ?? [],
            PageCount = info.PageCount,
            CoverUrl = PickCoverUrl(info.ImageLinks, isbn),
            GoogleBooksId = volume.Id.Trim()
        };
    }

    // ISBN-13 first; if there is none, use ISBN-10.
    public static string? PickIsbn(
        List<GoogleBooksIndustryIdentifier>? identifiers)
    {
        if (identifiers == null)
        {
            return null;
        }

        string? isbn13 = identifiers
            .FirstOrDefault(i => i.Type == "ISBN_13")?.Identifier;

        if (!string.IsNullOrWhiteSpace(isbn13))
        {
            return isbn13.Trim();
        }

        string? isbn10 = identifiers
            .FirstOrDefault(i => i.Type == "ISBN_10")?.Identifier;

        if (!string.IsNullOrWhiteSpace(isbn10))
        {
            return isbn10.Trim();
        }

        return null;
    }

    // Prefer Google Books covers, then Open Library,
    // and finally the local placeholder.
    public static string PickCoverUrl(
        GoogleBooksImageLinks? imageLinks,
        string? isbn)
    {
        string? url = imageLinks?.Thumbnail
                      ?? imageLinks?.SmallThumbnail;

        if (string.IsNullOrWhiteSpace(url))
        {
            return string.IsNullOrWhiteSpace(isbn)
                ? PlaceholderCoverUrl
                : string.Format(OpenLibraryCoverUrlFormat, isbn);
        }

        // Convert HTTP image URLs to HTTPS.
        if (url.StartsWith(
            "http://", StringComparison.OrdinalIgnoreCase))
        {
            url = "https://" + url.Substring("http://".Length);
        }

        return url;
    }
}   