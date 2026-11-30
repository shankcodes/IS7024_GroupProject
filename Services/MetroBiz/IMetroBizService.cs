namespace IS7024_GroupProject.Services.MetroBiz;

public interface IMetroBizService
{
    Task<PartnerAnalysesResult> GetHistoryAsync(CancellationToken cancellationToken = default);
}
