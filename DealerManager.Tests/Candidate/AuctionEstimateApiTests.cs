using System.Net;
using System.Net.Http.Json;
using DealerManager.Application.Dtos.Candidate;
using DealerManager.Domain.Entities;
using DealerManager.Domain.Enums;
using DealerManager.Infrastructure.Persistence;
using DealerManager.Tests.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
namespace DealerManager.Tests.Candidate;

public class AuctionEstimateApiTests
{
    private static CandidateAuctionDetailsDto Auction(decimal limit = 9000) => new() { Platform = "BCA", LotNumber = "123", MaxBid = limit };
    private static async Task<CandidateDetailsDto> Create(HttpClient client) {
        var response = await client.PostAsJsonAsync("/api/candidates", new CreateCandidateRequest {
            Make = "BMW", Model = "320d", AcquisitionType = CandidateAcquisitionType.Auction, AuctionDetails = Auction()
        }); response.EnsureSuccessStatusCode(); return (await response.Content.ReadFromJsonAsync<CandidateDetailsDto>())!;
    }
    private static CreateCandidateEstimateRequest Estimate(int id) => new() {
        CandidateId = id, ExpectedSellingPrice = 12000,
        AuctionTerms = new() { TargetProfit = 2000, FeeType = AuctionFeeType.Percentage, FeeValue = 5, Contingency = 500 },
        Items = [new() { Category = CostCategory.Purchase, EstimatedAmount = 8000 },
            new() { Category = CostCategory.Transport, EstimatedAmount = 1000 }]
    };

    [Fact]
    public async Task PreviewDoesNotWriteAndSavedVersionsPreserveTermsAndLimit()
    {
        using var factory = new CandidateApiFactory(); using var client = factory.CreateInitializedClient();
        var candidate = await Create(client); var request = Estimate(candidate.Id);
        var previewResponse = await client.PostAsJsonAsync("/api/candidates/auction-calculation", request);
        previewResponse.EnsureSuccessStatusCode();
        var preview = (await previewResponse.Content.ReadFromJsonAsync<AuctionEstimateAnalysisDto>())!;
        Assert.Equal(8095.23m, preview.RecommendedMaxBid); Assert.True(preview.PersonalLimitExceedsRecommended);
        Assert.Equal(1050, preview.ProfitAtPersonalMaxBid);
        Assert.Empty((await client.GetFromJsonAsync<CandidateDetailsDto>($"/api/candidates/{candidate.Id}"))!.EstimateHistory);
        var saveResponse = await client.PostAsJsonAsync("/api/candidates/estimates", request); saveResponse.EnsureSuccessStatusCode();
        var first = (await saveResponse.Content.ReadFromJsonAsync<CandidateEstimateDto>())!;
        Assert.Equal(preview.RecommendedMaxBid, first.AuctionAnalysis!.RecommendedMaxBid);
        Assert.Equal(9000, first.AuctionTerms!.PersonalMaxBid);
        (await client.PutAsJsonAsync($"/api/candidates/{candidate.Id}/auction-details", Auction(8000))).EnsureSuccessStatusCode();
        request.AuctionTerms!.FeeValue = 10;
        (await client.PostAsJsonAsync("/api/candidates/estimates", request)).EnsureSuccessStatusCode();
        var details = (await client.GetFromJsonAsync<CandidateDetailsDto>($"/api/candidates/{candidate.Id}"))!;
        var old = details.EstimateHistory.Single(e => e.Version == 1);
        Assert.Equal(5, old.AuctionTerms!.FeeValue); Assert.Equal(9000, old.AuctionTerms.PersonalMaxBid);
        Assert.Equal(8095.23m, old.AuctionAnalysis!.RecommendedMaxBid);
        Assert.Equal(8000, details.LatestEstimate!.AuctionTerms!.PersonalMaxBid);
        Assert.Equal(10300, details.EstimatedTotalCost);
        var list = (await client.GetFromJsonAsync<CandidateListResultDto>("/api/candidates"))!;
        Assert.Equal(10300, Assert.Single(list.Items).EstimatedTotalCost);
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<DealerManagerDbContext>();
        Assert.Equal(2, await db.CandidateAuctionEstimateTerms.CountAsync());
        Assert.Empty(await db.FinancialTransactions.ToListAsync()); Assert.Empty(await db.Vehicles.ToListAsync());
        Assert.Null(details.AskingPrice);
    }

    [Fact]
    public async Task DashboardIncludesVersionedFeesAndReserveWithoutAdditionalQueriesOrCashChanges()
    {
        using var factory = new DealerManager.Tests.Finance.FinanceApiFactory();
        using var client = factory.CreateInitializedClient();
        var candidate = await Create(client);
        (await client.PostAsJsonAsync("/api/candidates/estimates", Estimate(candidate.Id))).EnsureSuccessStatusCode();
        factory.Queries.Commands.Clear();
        var dashboard = (await client.GetFromJsonAsync<DealerManager.Application.Dtos.Dashboard.DashboardDto>("/api/dashboard"))!;
        var row = Assert.Single(dashboard.Candidates);
        Assert.Equal(9900, row.EstimatedTotalCost); Assert.Equal(2100, row.ExpectedProfit);
        Assert.Equal(CandidateAcquisitionType.Auction, row.AcquisitionType);
        Assert.Equal(0, dashboard.Financial.AvailableCash);
        Assert.InRange(factory.Queries.Commands.Count, 23, 25);
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("duplicateFee")]
    [InlineData("percentage")]
    [InlineData("negative")]
    [InlineData("fixedMinimum")]
    [InlineData("precision")]
    [InlineData("unknownType")]
    public async Task InvalidTermsCannotBePreviewedOrSaved(string invalid)
    {
        using var factory = new CandidateApiFactory(); using var client = factory.CreateInitializedClient();
        var candidate = await Create(client); var request = Estimate(candidate.Id);
        switch (invalid) {
            case "missing": request.AuctionTerms = null; break;
            case "duplicateFee": request.Items.Add(new() { Category = CostCategory.AuctionFee, EstimatedAmount = 50 }); break;
            case "percentage": request.AuctionTerms!.FeeValue = 101; break;
            case "negative": request.AuctionTerms!.Contingency = -1; break;
            case "fixedMinimum": request.AuctionTerms!.FeeType = AuctionFeeType.Fixed; request.AuctionTerms.MinimumFee = 50; break;
            case "precision": request.AuctionTerms!.TargetProfit = 0.001m; break;
            case "unknownType": request.AuctionTerms!.FeeType = (AuctionFeeType)99; break;
        }
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/candidates/auction-calculation", request)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/candidates/estimates", request)).StatusCode);
        Assert.Empty((await client.GetFromJsonAsync<CandidateDetailsDto>($"/api/candidates/{candidate.Id}"))!.EstimateHistory);
    }

    [Fact]
    public async Task DirectCandidateRejectsAuctionTermsAndLegacyAuctionHistoryRemainsReadable()
    {
        using var factory = new CandidateApiFactory(); using var client = factory.CreateInitializedClient();
        var directResponse = await client.PostAsJsonAsync("/api/candidates", new { make = "Ford", model = "Focus", askingPrice = 2000 });
        var direct = (await directResponse.Content.ReadFromJsonAsync<CandidateDetailsDto>())!;
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/candidates/estimates", Estimate(direct.Id))).StatusCode);
        var candidate = await Create(client);
        using (var scope = factory.Services.CreateScope()) {
            var db = scope.ServiceProvider.GetRequiredService<DealerManagerDbContext>();
            db.CandidateEstimates.Add(new() { CandidateId = candidate.Id, Version = 1, ExpectedSellingPrice = 10000,
                CandidateEstimateItems = [new() { Category = CostCategory.Purchase, EstimatedAmount = 5000 }, new() { Category = CostCategory.AuctionFee, EstimatedAmount = 500 }] });
            await db.SaveChangesAsync();
        }
        var details = (await client.GetFromJsonAsync<CandidateDetailsDto>($"/api/candidates/{candidate.Id}"))!;
        Assert.Null(details.LatestEstimate!.AuctionTerms); Assert.Null(details.LatestEstimate.AuctionAnalysis);
        Assert.Equal(5500, details.EstimatedTotalCost);
    }

    [Fact]
    public async Task AuctionCalculationsAndStoredTermsRemainTenantIsolated()
    {
        using var factory = new AuthApiFactory();
        var (clientA, _) = await factory.Register("calc-a@example.test", "Calculator A");
        var (clientB, userB) = await factory.Register("calc-b@example.test", "Calculator B");
        using (clientA) using (clientB) {
            var candidate = await Create(clientA); var request = Estimate(candidate.Id);
            (await clientA.PostAsJsonAsync("/api/candidates/estimates", request)).EnsureSuccessStatusCode();
            Assert.Equal(HttpStatusCode.NotFound, (await clientB.PostAsJsonAsync("/api/candidates/auction-calculation", request)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await clientB.PostAsJsonAsync("/api/candidates/estimates", request)).StatusCode);
            using var db = factory.TenantDb(userB.Dealership.Id);
            Assert.Empty(await db.CandidateAuctionEstimateTerms.ToListAsync());
        }
    }
}
