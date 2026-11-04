#nullable enable
namespace DealerManager.Application.Dtos.Candidate;
public class AuctionEstimateAnalysisDto
{
    public CandidateFinancialAnalysisDto FinancialAnalysis { get; init; } = new();
    public decimal CalculatedFee { get; init; }
    // Null means the profit target is unattainable even at a zero bid.
    public decimal? RecommendedMaxBid { get; init; }
    public decimal? PersonalMaxBid { get; init; }
    public decimal? ProfitAtPersonalMaxBid { get; init; }
    public bool PersonalLimitExceedsRecommended { get; init; }
    public bool ScenarioBelowTarget { get; init; }
}
