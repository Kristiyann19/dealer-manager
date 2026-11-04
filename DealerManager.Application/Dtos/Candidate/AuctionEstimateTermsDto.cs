#nullable enable
using DealerManager.Domain.Enums;
namespace DealerManager.Application.Dtos.Candidate;
public class AuctionEstimateTermsDto
{
    public decimal TargetProfit { get; init; }
    public AuctionFeeType FeeType { get; init; }
    public decimal FeeValue { get; init; }
    public decimal MinimumFee { get; init; }
    public decimal Contingency { get; init; }
    public decimal? PersonalMaxBid { get; init; }
}
