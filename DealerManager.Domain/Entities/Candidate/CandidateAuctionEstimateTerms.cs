#nullable enable
using DealerManager.Domain.Common;
using DealerManager.Domain.Enums;
namespace DealerManager.Domain.Entities;

// Versioned inputs, never calculated totals or actual payments. All money is EUR.
public class CandidateAuctionEstimateTerms : Entity
{
    public int CandidateEstimateId { get; set; }
    public decimal TargetProfit { get; set; }
    public AuctionFeeType FeeType { get; set; }
    public decimal FeeValue { get; set; }
    public decimal MinimumFee { get; set; }
    public decimal Contingency { get; set; }
    public decimal? PersonalMaxBid { get; set; }
    public CandidateEstimate CandidateEstimate { get; set; } = null!;
}
