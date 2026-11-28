using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace IS7024_GroupProject.Services.MetroBiz;

public sealed class MetroBizService(
    HttpClient httpClient,
    ILogger<MetroBizService> logger) : IMetroBizService
{
    public async Task<PartnerAnalysesResult> GetHistoryAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using HttpResponseMessage response = await httpClient.GetAsync("api/history", cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("MetroBiz returned {StatusCode}.", (int)response.StatusCode);
                return PartnerAnalysesResult.Unavailable();
            }

            var analyses = await response.Content.ReadFromJsonAsync<List<MetroBizAnalysisDto>>(
                new JsonSerializerOptions(JsonSerializerDefaults.Web), cancellationToken);

            return analyses is { Count: > 0 }
                ? PartnerAnalysesResult.Success(analyses)
                : PartnerAnalysesResult.Empty();
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Could not reach MetroBiz Advisor.");
            return PartnerAnalysesResult.Unavailable();
        }
        catch (TaskCanceledException exception)
        {
            logger.LogWarning(exception, "MetroBiz Advisor request timed out or was canceled.");
            return PartnerAnalysesResult.Unavailable();
        }
        catch (JsonException exception)
        {
            logger.LogWarning(exception, "MetroBiz Advisor returned invalid JSON.");
            return PartnerAnalysesResult.Unavailable();
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "MetroBiz Advisor request failed unexpectedly.");
            return PartnerAnalysesResult.Unavailable();
        }
    }
}
