using System.ComponentModel.DataAnnotations;
using DealerManager.Domain.Enums;
namespace DealerManager.Application.Dtos.Candidate;

public class AuctionEstimateTermsRequest : IValidatableObject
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
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (FeeType == AuctionFeeType.Percentage && FeeValue > 100)
            yield return new ValidationResult("Percentage must not exceed 100.", [nameof(FeeValue)]);
        if (FeeType == AuctionFeeType.Fixed && MinimumFee != 0)
            yield return new ValidationResult("A minimum fee applies only to percentage fees.", [nameof(MinimumFee)]);
        foreach (var (name, amount) in new[] { (nameof(TargetProfit), TargetProfit), (nameof(FeeValue), FeeValue),
            (nameof(MinimumFee), MinimumFee), (nameof(Contingency), Contingency) })
            if (decimal.Round(amount, 2) != amount)
                yield return new ValidationResult("Use at most two decimal places.", [name]);
    }
}
