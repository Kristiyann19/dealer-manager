using DealerManager.Infrastructure.Service.DomainValidations;
using System.Globalization;
using DealerManager.Domain.Entities;
using DealerManager.Domain.Enums;
using DealerManager.Infrastructure.Service.Candidate;
namespace DealerManager.Tests.Candidate;

public class AuctionCalculatorTests
{
    private static CandidateEstimate Estimate(decimal sale, decimal bid, decimal other, decimal target,
        AuctionFeeType type, decimal fee, decimal minimum = 0, decimal reserve = 0, decimal? personal = null) => new() {
        ExpectedSellingPrice = sale,
        AuctionTerms = new() { TargetProfit = target, FeeType = type, FeeValue = fee,
            MinimumFee = minimum, Contingency = reserve, PersonalMaxBid = personal },
        CandidateEstimateItems = [new() { Category = CostCategory.Purchase, EstimatedAmount = bid },
            new() { Category = CostCategory.Transport, EstimatedAmount = other }]
    };

    [Theory]
    [InlineData(AuctionFeeType.Fixed, 500, 0, "8500")]
    [InlineData(AuctionFeeType.Percentage, 5, 0, "8571.42")]
    [InlineData(AuctionFeeType.Percentage, 5, 500, "8500")]
    [InlineData(AuctionFeeType.Percentage, 0, 500, "8500")]
    [InlineData(AuctionFeeType.Fixed, 0, 0, "9000")]
    [InlineData(AuctionFeeType.Percentage, 100, 0, "4500")]
    public void MaximumIsAffordableAndTheNextCentMissesTarget(AuctionFeeType type, int fee, int minimum, string expected)
    {
        var calculator = DealerManager.Tests.Candidate.CandidateTestStore.CreateCalculator();
        var estimate = Estimate(12000, 8000, 800, 2000, type, fee, minimum, reserve: 200, personal: 10000);
        var result = calculator.CalculateAuction(estimate);
        Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture), result.RecommendedMaxBid);
        Assert.True(result.PersonalLimitExceedsRecommended);
        Assert.True(result.ProfitAtPersonalMaxBid < 2000);
        estimate.CandidateEstimateItems.First().EstimatedAmount = result.RecommendedMaxBid!.Value;
        Assert.True(calculator.CalculateAuction(estimate).FinancialAnalysis.ExpectedProfit >= 2000);
        estimate.CandidateEstimateItems.First().EstimatedAmount += 0.01m;
        Assert.True(calculator.CalculateAuction(estimate).FinancialAnalysis.ExpectedProfit < 2000);
    }

    [Fact]
    public void ReserveAndFeeAreIncludedExactlyOnceAndNoLimitDoesNotInventProfit()
    {
        var result = DealerManager.Tests.Candidate.CandidateTestStore.CreateCalculator().CalculateAuction(Estimate(12000, 8000, 1000, 2000, AuctionFeeType.Percentage, 5, reserve: 500));
        Assert.Equal(400, result.CalculatedFee);
        Assert.Equal(9900, result.FinancialAnalysis.EstimatedTotalCost);
        Assert.Equal(2100, result.FinancialAnalysis.ExpectedProfit);
        Assert.Equal(8095.23m, result.RecommendedMaxBid);
        Assert.Null(result.PersonalMaxBid); Assert.Null(result.ProfitAtPersonalMaxBid);
        Assert.False(result.PersonalLimitExceedsRecommended);
    }

    [Fact]
    public void UnattainableTargetIsDifferentFromZeroMaximum()
    {
        var calculator = DealerManager.Tests.Candidate.CandidateTestStore.CreateCalculator();
        var estimate = Estimate(1000, 200, 1000, 0, AuctionFeeType.Fixed, 0, personal: 100);
        Assert.Equal(0, calculator.CalculateAuction(estimate).RecommendedMaxBid);
        estimate.AuctionTerms!.FeeValue = 0.01m;
        var result = calculator.CalculateAuction(estimate);
        Assert.Null(result.RecommendedMaxBid); Assert.True(result.PersonalLimitExceedsRecommended);
        Assert.True(result.ScenarioBelowTarget); Assert.Equal(-200.01m, result.FinancialAnalysis.ExpectedProfit);
    }

    [Fact]
    public void RoundsPercentageFeesUpAndRejectsOverflowAndDuplicateFeeRows()
    {
        var calculator = DealerManager.Tests.Candidate.CandidateTestStore.CreateCalculator();
        var estimate = Estimate(1, 0.01m, 0, 0, AuctionFeeType.Percentage, 5);
        Assert.Equal(0.01m, calculator.CalculateAuction(estimate).CalculatedFee);
        estimate.ExpectedSellingPrice = decimal.MaxValue;
        Assert.Throws<DomainErrorException>(() => calculator.CalculateAuction(estimate));
        estimate.ExpectedSellingPrice = 1;
        estimate.CandidateEstimateItems.Add(new() { Category = CostCategory.AuctionFee, EstimatedAmount = 1 });
        Assert.Throws<DomainErrorException>(() => calculator.CalculateAuction(estimate));
    }
}
