namespace IS7024_GroupProject.Services.MetroBiz;

public sealed class MetroBizAnalysisDto
{
    public string? Neighborhood { get; set; }
    public string? BusinessType { get; set; }
    public int? ReportedCrimes { get; set; }
    public int? BuildingPermits { get; set; }
    public decimal? SafetyScore { get; set; }
    public decimal? GrowthScore { get; set; }
    public decimal? OverallScore { get; set; }
}
