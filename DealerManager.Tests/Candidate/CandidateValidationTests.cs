using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DealerManager.Application.Dtos.Candidate;
using DealerManager.Application.Dtos.DomainValidations;
using DealerManager.Domain.Enums;
using DealerManager.Domain.Enums.DomainValidations.CandidateErrorCodes;
using DealerManager.Infrastructure.Service.DomainValidations;
using DealerManager.Infrastructure.Service.Validations.Candidate;
using Microsoft.EntityFrameworkCore;

namespace DealerManager.Tests.Candidate;

public class CandidateValidationTests
{
    [Theory]
    [InlineData("year", CandidateErrorCode.Candidate_InvalidYear)]
    [InlineData("missingPrice", CandidateErrorCode.Candidate_AskingPriceRequiredForDirectPurchase)]
    [InlineData("directAuctionDetails", CandidateErrorCode.Candidate_AuctionDetailsNotAllowedForDirectPurchase)]
    [InlineData("auctionPrice", CandidateErrorCode.Candidate_AskingPriceNotAllowedForAuction)]
    [InlineData("missingAuctionDetails", CandidateErrorCode.Candidate_AuctionDetailsRequired)]
    [InlineData("url", CandidateErrorCode.Candidate_InvalidAuctionListingUrl)]
    [InlineData("precision", CandidateErrorCode.Candidate_InvalidMonetaryPrecision)]
    public async Task InvalidCandidateReturnsSpecificCodeWithoutWriting(string scenario, CandidateErrorCode expected)
    {
        using var store = new CandidateTestStore();
        var request = new CreateCandidateRequest { Make = "BMW", Model = "X1", Year = 2020, AskingPrice = 3000 };
        switch (scenario)
        {
            case "year": request.Year = store.Clock.Now.Year + 2; break;
            case "missingPrice": request.AskingPrice = null; break;
            case "directAuctionDetails": request.AuctionDetails = new() { Platform = "BCA", LotNumber = "1" }; break;
            default:
                request.AcquisitionType = CandidateAcquisitionType.Auction;
                request.AskingPrice = scenario == "auctionPrice" ? 3000 : null;
                request.AuctionDetails = scenario == "missingAuctionDetails" ? null : new() { Platform = "BCA", LotNumber = "1" };
                if (scenario == "url") request.AuctionDetails!.ListingUrl = "file:///private";
                if (scenario == "precision") request.AuctionDetails!.MaxBid = 1.001m;
                break;
        }

        var exception = await Assert.ThrowsAsync<DomainErrorException>(() => store.Service.CreateCandidate(request, default));
        Assert.Equal(expected, exception.ErrorMessage.ErrorCode);
        Assert.False(string.IsNullOrWhiteSpace(exception.Message));
        Assert.Empty(await store.Context.Candidates.ToListAsync());
    }

    [Theory]
    [InlineData("percentage", CandidateErrorCode.Candidate_AuctionFeePercentageOutOfRange)]
    [InlineData("minimum", CandidateErrorCode.Candidate_MinimumAuctionFeeRequiresPercentageFee)]
    [InlineData("precision", CandidateErrorCode.Candidate_InvalidMonetaryPrecision)]
    [InlineData("duplicateFee", CandidateErrorCode.Candidate_AuctionFeeMustBeConfiguredInTerms)]
    [InlineData("missingPurchase", CandidateErrorCode.Candidate_EstimateMustContainExactlyOnePurchaseItem)]
    [InlineData("nullItems", CandidateErrorCode.Candidate_EstimateItemsRequired)]
    public void InvalidEstimatePropertiesReturnSpecificCode(string scenario, CandidateErrorCode expected)
    {
        var domain = new DomainValidatorService();
        var validator = new CandidateEstimateValidationService(domain, new CandidateValidationService(domain, new FixedTimeProvider()));
        var request = new CreateCandidateEstimateRequest
        {
            CandidateId = 1, ExpectedSellingPrice = 10000,
            Items = [new() { Category = CostCategory.Purchase, EstimatedAmount = 5000 }],
            AuctionTerms = new() { FeeType = AuctionFeeType.Percentage, FeeValue = 5 }
        };
        switch (scenario)
        {
            case "percentage": request.AuctionTerms.FeeValue = 101; break;
            case "minimum": request.AuctionTerms.FeeType = AuctionFeeType.Fixed; request.AuctionTerms.MinimumFee = 1; break;
            case "precision": request.AuctionTerms.TargetProfit = 0.001m; break;
            case "duplicateFee": request.Items.Add(new() { Category = CostCategory.AuctionFee, EstimatedAmount = 1 }); break;
            case "missingPurchase": request.Items[0].Category = CostCategory.Transport; break;
            case "nullItems": request.Items = null!; break;
        }

        var exception = Assert.Throws<DomainErrorException>(() => validator.ValidateProperties(request));
        Assert.Equal(expected, exception.ErrorMessage.ErrorCode);
    }

    [Fact]
    public async Task ApiReturnsNamedDomainCodesWithValidationNotFoundAndConflictStatuses()
    {
        using var factory = new CandidateApiFactory();
        using var client = factory.CreateInitializedClient();
        var invalid = await client.PostAsJsonAsync("/api/candidates", new { make = "BMW", model = "X1", year = 9999, askingPrice = 1000 });
        await AssertProblem(invalid, HttpStatusCode.BadRequest, CandidateErrorCode.Candidate_InvalidYear);
        await AssertProblem(await client.GetAsync("/api/candidates/999"), HttpStatusCode.NotFound, CandidateErrorCode.Candidate_NotFound);

        var created = await client.PostAsJsonAsync("/api/candidates", new { make = "BMW", model = "X1", askingPrice = 1000 });
        created.EnsureSuccessStatusCode();
        var candidate = (await created.Content.ReadFromJsonAsync<CandidateDetailsDto>())!;
        await AssertProblem(await client.PostAsync($"/api/candidates/{candidate.Id}/approve", null),
            HttpStatusCode.Conflict, CandidateErrorCode.Candidate_CannotApproveWithoutEstimate);
        var details = (await client.GetFromJsonAsync<CandidateDetailsDto>($"/api/candidates/{candidate.Id}"))!;
        Assert.Equal(CandidateStatus.UnderReview, details.Status);
        Assert.Empty(details.EstimateHistory);
    }

    [Fact]
    public void FinancialOverflowAndDuplicateAuctionFeeHaveDifferentCodes()
    {
        var calculator = CandidateTestStore.CreateCalculator();
        var overflow = Assert.Throws<DomainErrorException>(() => calculator.Calculate(0, [decimal.MaxValue, 1]));
        Assert.Equal(CandidateErrorCode.Candidate_FinancialAmountOverflow, overflow.ErrorMessage.ErrorCode);
        var duplicateFee = Assert.Throws<DomainErrorException>(() => calculator.CalculateAuction(new()
        {
            AuctionTerms = new(),
            CandidateEstimateItems = [new() { Category = CostCategory.Purchase }, new() { Category = CostCategory.AuctionFee }]
        }));
        Assert.Equal(CandidateErrorCode.Candidate_AuctionFeeMustBeConfiguredInTerms, duplicateFee.ErrorMessage.ErrorCode);
    }

    [Fact]
    public void DomainErrorMessageSerializesEnumAsItsName()
    {
        var message = new DomainErrorMessage(CandidateErrorCode.Candidate_NotFound, errorText: "Candidate not found.");
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(message, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        Assert.Equal(nameof(CandidateErrorCode.Candidate_NotFound), json.RootElement.GetProperty("errorCode").GetString());
    }

    private static async Task AssertProblem(HttpResponseMessage response, HttpStatusCode status, CandidateErrorCode code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(code.ToString(), json.RootElement.GetProperty("errorCode").GetString());
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("detail").GetString()));
    }
}
