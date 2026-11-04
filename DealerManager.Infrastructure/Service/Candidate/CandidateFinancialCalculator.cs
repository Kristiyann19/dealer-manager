using DealerManager.Application.Dtos.Candidate;
using DealerManager.Domain.Entities;
using DealerManager.Domain.Enums;
using DealerManager.Application.IService.Candidate;
using System.ComponentModel.DataAnnotations;

namespace DealerManager.Infrastructure.Service.Candidate
{
    public class CandidateFinancialCalculator : ICandidateFinancialCalculator
    {
        public CandidateFinancialAnalysisDto Calculate(CandidateEstimate estimate)
            => estimate.AuctionTerms == null
                ? Calculate(estimate.ExpectedSellingPrice, estimate.CandidateEstimateItems.Select(i => i.EstimatedAmount))
                : CalculateAuction(estimate).FinancialAnalysis;

        public AuctionEstimateAnalysisDto CalculateAuction(CandidateEstimate estimate)
        {
            var terms = estimate.AuctionTerms ?? throw new ValidationException("Auction terms are required.");
            var purchases = estimate.CandidateEstimateItems.Where(i => i.Category == CostCategory.Purchase).ToList();
            if (purchases.Count != 1 || estimate.CandidateEstimateItems.Any(i => i.Category == CostCategory.AuctionFee))
                throw new ValidationException("Use one purchase item and configure the auction fee only in auction terms.");
            if (estimate.ExpectedSellingPrice < 0 || estimate.CandidateEstimateItems.Any(i => i.EstimatedAmount < 0)
                || terms.TargetProfit < 0 || terms.FeeValue < 0 || terms.MinimumFee < 0 || terms.Contingency < 0
                || terms.PersonalMaxBid < 0 || !Enum.IsDefined(terms.FeeType)
                || (terms.FeeType == AuctionFeeType.Percentage && terms.FeeValue > 100)
                || (terms.FeeType == AuctionFeeType.Fixed && terms.MinimumFee != 0))
                throw new ValidationException("Invalid auction calculation inputs.");
            try
            {
                // Round variable fees upwards to a cent: the recommendation must not overstate affordability.
                decimal Fee(decimal bid) => terms.FeeType == AuctionFeeType.Fixed ? terms.FeeValue
                    : Math.Max(terms.MinimumFee, decimal.Ceiling(bid * terms.FeeValue) / 100m);
                var bid = purchases[0].EstimatedAmount;
                var other = estimate.CandidateEstimateItems.Where(i => i.Category != CostCategory.Purchase).Sum(i => i.EstimatedAmount)
                    + terms.Contingency;
                var fee = Fee(bid);
                var analysis = Calculate(estimate.ExpectedSellingPrice, [bid, other, fee]);
                var budget = estimate.ExpectedSellingPrice - terms.TargetProfit - other;
                decimal? maximum = null;
                if (budget >= Fee(0))
                {
                    // Binary search in cents handles the minimum-fee threshold and conservative fee rounding.
                    var low = 0m;
                    var high = decimal.Floor(budget * 100m);
                    while (low < high)
                    {
                        var middle = low + decimal.Ceiling((high - low) / 2m);
                        var amount = middle / 100m;
                        if (amount + Fee(amount) <= budget) low = middle;
                        else high = middle - 1m;
                    }
                    maximum = low / 100m;
                }
                return new AuctionEstimateAnalysisDto
                {
                    FinancialAnalysis = analysis, CalculatedFee = fee, RecommendedMaxBid = maximum,
                    PersonalMaxBid = terms.PersonalMaxBid,
                    ProfitAtPersonalMaxBid = terms.PersonalMaxBid is { } cap
                        ? estimate.ExpectedSellingPrice - cap - other - Fee(cap) : null,
                    PersonalLimitExceedsRecommended = terms.PersonalMaxBid.HasValue && (!maximum.HasValue || terms.PersonalMaxBid > maximum),
                    ScenarioBelowTarget = analysis.ExpectedProfit < terms.TargetProfit
                };
            }
            catch (OverflowException)
            {
                throw new ValidationException("The financial amounts exceed the supported decimal range.");
            }
        }

        public CandidateFinancialAnalysisDto Calculate(decimal expectedSellingPrice, IEnumerable<decimal> estimatedAmounts)
        {
            ArgumentNullException.ThrowIfNull(estimatedAmounts);
            try
            {
                var total = estimatedAmounts.Sum();
                var profit = expectedSellingPrice - total;
                return new CandidateFinancialAnalysisDto
                {
                    EstimatedTotalCost = total,
                    ExpectedProfit = profit,
                    ExpectedRoi = total == 0 ? 0 : profit / total * 100m
                };
            }
            catch (OverflowException)
            {
                throw new ValidationException("The financial amounts exceed the supported decimal range.");
            }
        }
    }
}
