namespace IS7024_GroupProject.Services.MetroBiz;

public enum PartnerAnalysesStatus
{
    Success,
    Empty,
    Unavailable
}

public sealed class PartnerAnalysesResult
{
    public const string NoAnalysesMessage = "No analyses available from MetroBiz Advisor yet.";
    public const string UnavailableMessage = "The partner service isn't available right now.";

    public PartnerAnalysesStatus Status { get; private init; }
    public IReadOnlyList<MetroBizAnalysisDto> Analyses { get; private init; } = [];
    public string? Message { get; private init; }

    public static PartnerAnalysesResult Success(IEnumerable<MetroBizAnalysisDto> analyses) =>
        new()
        {
            Status = PartnerAnalysesStatus.Success,
            Analyses = analyses.ToArray()
        };

    public static PartnerAnalysesResult Empty() =>
        new()
        {
            Status = PartnerAnalysesStatus.Empty,
            Message = NoAnalysesMessage
        };

    public static PartnerAnalysesResult Unavailable() =>
        new()
        {
            Status = PartnerAnalysesStatus.Unavailable,
            Message = UnavailableMessage
        };
}
