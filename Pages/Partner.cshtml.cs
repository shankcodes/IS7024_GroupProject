using System.Globalization;
using IS7024_GroupProject.Services.MetroBiz;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IS7024_GroupProject.Pages;

public sealed class PartnerModel(IMetroBizService metroBizService) : PageModel
{
    public IReadOnlyList<MetroBizAnalysisDto> Analyses { get; private set; } = [];
    public string? Message { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        try
        {
            PartnerAnalysesResult result = await metroBizService.GetHistoryAsync(cancellationToken);
            Analyses = result.Analyses;
            Message = result.Message;
        }
        catch (Exception)
        {
            Analyses = [];
            Message = PartnerAnalysesResult.UnavailableMessage;
        }

        return Page();
    }

    public static string FormatScore(decimal? value) =>
        value?.ToString("0.0", CultureInfo.InvariantCulture) ?? "—";

    public static string FormatCount(int? value) =>
        value?.ToString("0", CultureInfo.InvariantCulture) ?? "—";
}
