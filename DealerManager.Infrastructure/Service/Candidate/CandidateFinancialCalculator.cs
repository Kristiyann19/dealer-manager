using DealerManager.Application.Dtos.Candidate;
using DealerManager.Domain.Entities;
using DealerManager.Domain.Enums;
using DealerManager.Application.IService.Candidate;
using DealerManager.Application.IService.DomainValidations;
using DealerManager.Application.IService.Validations.Candidate;
using DealerManager.Domain.Enums.DomainValidations.CandidateErrorCodes;

namespace DealerManager.Infrastructure.Service.Candidate
{
    public class CandidateFinancialCalculator : ICandidateFinancialCalculator
    {
        private readonly IDomainValidatorService domainValidatorService;
        private readonly ICandidateEstimateValidationService candidateEstimateValidationService;

        public CandidateFinancialCalculator(IDomainValidatorService domainValidatorService,
            ICandidateEstimateValidationService candidateEstimateValidationService)
        {
            this.domainValidatorService = domainValidatorService;
            this.candidateEstimateValidationService = candidateEstimateValidationService;
        }

        public CandidateFinancialAnalysisDto Calculate(CandidateEstimate estimate)
            => estimate.AuctionTerms == null
                ? Calculate(estimate.ExpectedSellingPrice, estimate.CandidateEstimateItems.Select(i => i.EstimatedAmount))
                : CalculateAuction(estimate).FinancialAnalysis;

        public AuctionEstimateAnalysisDto CalculateAuction(CandidateEstimate estimate)
        {
            candidateEstimateValidationService.AuctionCalculationValidation(estimate);
            var terms = estimate.AuctionTerms;
            var purchase = estimate.CandidateEstimateItems.Single(item => item.Category == CostCategory.Purchase);
            try
            {
                // Round variable fees upwards to a cent: the recommendation must not overstate affordability.
                decimal Fee(decimal bid) => terms.FeeType == AuctionFeeType.Fixed ? terms.FeeValue
                    : Math.Max(terms.MinimumFee, decimal.Ceiling(bid * terms.FeeValue) / 100m);
                var bid = purchase.EstimatedAmount;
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
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_FinancialAmountOverflow, errorText: "The financial amounts exceed the supported decimal range.");
                throw;
            }
        }

        public CandidateFinancialAnalysisDto Calculate(decimal expectedSellingPrice, IEnumerable<decimal> estimatedAmounts)
        {
            if (estimatedAmounts == null)
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_EstimateItemsRequired, errorText: "Estimated amounts are required.");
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
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_FinancialAmountOverflow, errorText: "The financial amounts exceed the supported decimal range.");
                throw;
            }
        }
    }
}
