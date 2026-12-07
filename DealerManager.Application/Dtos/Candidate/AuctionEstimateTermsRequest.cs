using System.ComponentModel.DataAnnotations;
using DealerManager.Domain.Enums;
namespace DealerManager.Application.Dtos.Candidate;

public class AuctionEstimateTermsRequest
{
    [Range(typeof(decimal), "0", "9999999999999")]
    public decimal TargetProfit { get; set; }
    [EnumDataType(typeof(AuctionFeeType))]
    public AuctionFeeType FeeType { get; set; }
    [Range(typeof(decimal), "0", "9999999999999")]
    public decimal FeeValue { get; set; }
    [Range(typeof(decimal), "0", "9999999999999")]
    public decimal MinimumFee { get; set; }
    [Range(typeof(decimal), "0", "9999999999999")]
    public decimal Contingency { get; set; }
}
