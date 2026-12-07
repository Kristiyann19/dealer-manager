using DealerManager.Domain.Enums.DomainValidations.CandidateErrorCodes;
using DealerManager.Infrastructure.Service.DomainValidations;
using DealerManager.Application.Dtos.Candidate;
using DealerManager.Application.FilterDtos.Candidate;
using DealerManager.Application.IService.Candidate;
using DealerManager.Application.IRepository;
using DealerManager.Domain.Entities;
using DealerManager.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Data;

namespace DealerManager.Tests.Candidate;

public class CandidateServiceTests
{
    private static readonly CancellationToken Token = CancellationToken.None;

    private static CreateCandidateRequest NewCandidate() => new()
    {
        Make = " BMW ", Model = " X1 ", Year = 2013, Mileage = 142000,
        AskingPrice = 3000, Notes = "Original evaluation"
    };

    private static CreateCandidateEstimateRequest Estimate(int candidateId) => new()
    {
        CandidateId = candidateId, ExpectedSellingPrice = 7000, Notes = "First estimate",
        Items =
        [
            new() { Category = CostCategory.Purchase, Description = " Purchase ", EstimatedAmount = 3000 },
            new() { Category = CostCategory.Transport, Description = "Transport", EstimatedAmount = 660 },
            new() { Category = CostCategory.Repair, Description = "Repair", EstimatedAmount = 1200 },
            new() { Category = CostCategory.Cleaning, Description = "Cleaning", EstimatedAmount = 120 },
            new() { Category = CostCategory.Documents, Description = "Documents", EstimatedAmount = 200 }
        ]
    };

    [Fact]
    public async Task CreateSetsBackendFieldsAndAllowsNoEstimate()
    {
        using var store = new CandidateTestStore();
        var candidate = await store.Service.CreateCandidate(NewCandidate(), Token);

        Assert.True(candidate.Id > 0);
        Assert.Equal("BMW", candidate.Make);
        Assert.Equal("X1", candidate.Model);
        Assert.Equal(CandidateStatus.UnderReview, candidate.Status);
        Assert.Equal(store.Clock.Now, candidate.CreatedAt);
        Assert.Null(candidate.RejectedAt);
        Assert.Null(candidate.PurchasedAt);
        Assert.Null(candidate.LatestEstimate);
        Assert.Null(candidate.EstimatedTotalCost);
        Assert.Equal(3000m, candidate.AskingPrice);
        Assert.Null(candidate.ExpectedSellingPrice);
        Assert.Empty(candidate.EstimateHistory);
        Assert.Equal(1, await store.Context.Candidates.CountAsync());
    }

    [Fact]
    public async Task LegacyCandidatesDoNotInventAnAskingPriceFromTheSellingPrice()
    {
        using var store = new CandidateTestStore();
        var legacy = new DealerManager.Domain.Entities.Candidate { Make = "BMW", Model = "Legacy", ExpectedSellingPrice = 7000 };
        store.Context.Candidates.Add(legacy);
        await store.Context.SaveChangesAsync();
        var details = await store.Service.GetCandidateDetails(legacy.Id, Token);
        Assert.Null(details.AskingPrice);
        Assert.Null(details.ExpectedSellingPrice);
        Assert.Null(Assert.Single((await store.Service.GetCandidates(new(), Token)).Items).AskingPrice);
    }

    [Theory]
    [InlineData("make")]
    [InlineData("model")]
    [InlineData("oldYear")]
    [InlineData("futureYear")]
    [InlineData("mileage")]
    [InlineData("price")]
    [InlineData("missingPrice")]
    public async Task CreateRejectsInvalidInputBeforeWriting(string field)
    {
        using var store = new CandidateTestStore();
        var request = NewCandidate();
        switch (field)
        {
            case "make": request.Make = " "; break;
            case "model": request.Model = ""; break;
            case "oldYear": request.Year = 1885; break;
            case "futureYear": request.Year = 2028; break;
            case "mileage": request.Mileage = -1; break;
            case "price": request.AskingPrice = -0.01m; break;
            case "missingPrice": request.AskingPrice = null; break;
        }

        await AssertDomainError(field switch
        {
            "oldYear" or "futureYear" => CandidateErrorCode.Candidate_InvalidYear,
            "missingPrice" => CandidateErrorCode.Candidate_AskingPriceRequiredForDirectPurchase,
            _ => CandidateErrorCode.Candidate_InvalidRequest
        }, () => store.Service.CreateCandidate(request, Token));
        Assert.Empty(await store.Context.Candidates.ToListAsync());
    }

    [Fact]
    public async Task VersionsPreserveItemsAndUseHighestVersionForLatestAnalysis()
    {
        using var store = new CandidateTestStore();
        var candidate = await store.Service.CreateCandidate(NewCandidate(), Token);
        var first = await store.Service.CreateCandidateEstimate(Estimate(candidate.Id), Token);
        Assert.Equal(1, first.Version);
        Assert.Equal(5180m, first.FinancialAnalysis.EstimatedTotalCost);
        Assert.Equal(1820m, first.FinancialAnalysis.ExpectedProfit);
        Assert.Equal(35.14m, Math.Round(first.FinancialAnalysis.ExpectedRoi, 2));
        Assert.All(first.Items, item => Assert.True(item.Id > 0));
        Assert.Equal("Purchase", first.Items[0].Description);

        var request = Estimate(candidate.Id);
        request.ExpectedSellingPrice = 7500;
        request.Items[2].EstimatedAmount = 1600;
        request.Notes = "Revised repair costs";
        var second = await store.Service.CreateCandidateEstimate(request, Token);
        Assert.Equal(2, second.Version);
        Assert.NotEqual(first.Id, second.Id);

        store.Context.ChangeTracker.Clear();
        var details = await store.Service.GetCandidateDetails(candidate.Id, Token);
        Assert.Equal(second.Id, details.LatestEstimate!.Id);
        Assert.Equal(7500m, details.ExpectedSellingPrice);
        Assert.Equal(3000m, details.AskingPrice);
        Assert.Equal(5580m, details.EstimatedTotalCost);
        Assert.Equal(1920m, details.ExpectedProfit);
        Assert.Equal(new[] { 2, 1 }, details.EstimateHistory.Select(estimate => estimate.Version));
        var persistedFirst = details.EstimateHistory.Single(estimate => estimate.Version == 1);
        Assert.Equal(7000m, persistedFirst.ExpectedSellingPrice);
        Assert.Equal("First estimate", persistedFirst.Notes);
        Assert.Equal(1200m, persistedFirst.Items.Single(item => item.Category == CostCategory.Repair).EstimatedAmount);
        Assert.All(details.EstimateHistory, estimate => Assert.False(estimate.IsDecisionSnapshot));
        Assert.Equal(10, await store.Context.CandidateEstimateItems.CountAsync());
        Assert.Empty(await store.Context.Vehicles.ToListAsync());
        Assert.Empty(await store.Context.FinancialTransactions.ToListAsync());
        Assert.Empty(await store.Context.CapitalAccounts.ToListAsync());

        var list = await store.Service.GetCandidates(new CandidateFilterDto(), Token);
        Assert.Equal(5580m, Assert.Single(list.Items).EstimatedTotalCost);
        Assert.Equal(2, (await store.Service.GetEstimateHistory(candidate.Id, Token)).Count);
    }

    [Fact]
    public async Task VersionUsesMaxRatherThanCountAndPreservesExistingSnapshot()
    {
        using var store = new CandidateTestStore();
        var candidate = await store.Service.CreateCandidate(NewCandidate(), Token);
        var old = new CandidateEstimate
        {
            CandidateId = candidate.Id, Version = 7, ExpectedSellingPrice = 6000,
            CreatedAt = store.Clock.Now.AddDays(-1), IsDecisionSnapshot = true,
            CandidateEstimateItems = [new() { Category = CostCategory.Purchase, Description = "Original", EstimatedAmount = 2000 }]
        };
        store.Context.CandidateEstimates.Add(old);
        await store.Context.SaveChangesAsync();
        var next = await store.Service.CreateCandidateEstimate(Estimate(candidate.Id), Token);

        Assert.Equal(8, next.Version);
        await store.Service.ApproveCandidate(candidate.Id, Token);
        store.Context.ChangeTracker.Clear();
        var unchanged = await store.Context.CandidateEstimates.Include(estimate => estimate.CandidateEstimateItems).SingleAsync(estimate => estimate.Id == old.Id);
        Assert.True(unchanged.IsDecisionSnapshot);
        Assert.Equal(2000m, Assert.Single(unchanged.CandidateEstimateItems).EstimatedAmount);
        Assert.False(next.IsDecisionSnapshot);
    }

    [Theory]
    [InlineData("empty")]
    [InlineData("null")]
    [InlineData("nullItem")]
    [InlineData("category")]
    [InlineData("amount")]
    [InlineData("price")]
    [InlineData("missingPurchase")]
    [InlineData("duplicatePurchase")]
    public async Task InvalidEstimatesDoNotWritePartialHistory(string field)
    {
        using var store = new CandidateTestStore();
        var candidate = await store.Service.CreateCandidate(NewCandidate(), Token);
        var request = Estimate(candidate.Id);
        request.Items[0].EstimatedAmount = 2500;
        switch (field)
        {
            case "empty": request.Items.Clear(); break;
            case "null": request.Items = null!; break;
            case "nullItem": request.Items.Add(null!); break;
            case "category": request.Items[0].Category = (CostCategory)999; break;
            case "amount": request.Items[0].EstimatedAmount = -1; break;
            case "price": request.ExpectedSellingPrice = -1; break;
            case "missingPurchase": request.Items.RemoveAt(0); break;
            case "duplicatePurchase": request.Items.Add(new() { Category = CostCategory.Purchase, Description = "Duplicate", EstimatedAmount = 100 }); break;
        }

        await AssertDomainError(field switch
        {
            "empty" or "null" => CandidateErrorCode.Candidate_EstimateItemsRequired,
            "missingPurchase" or "duplicatePurchase" => CandidateErrorCode.Candidate_EstimateMustContainExactlyOnePurchaseItem,
            _ => CandidateErrorCode.Candidate_InvalidRequest
        }, () => store.Service.CreateCandidateEstimate(request, Token));
        Assert.Empty(await store.Context.CandidateEstimates.ToListAsync());
        Assert.Empty(await store.Context.CandidateEstimateItems.ToListAsync());
        store.Context.ChangeTracker.Clear();
        Assert.Equal(3000m, (await store.Service.GetCandidateDetails(candidate.Id, Token)).AskingPrice);
    }

    [Theory]
    [InlineData(2500)]
    [InlineData(0)]
    public async Task PurchasePriceUpdatesFromFirstEstimateAndLaterVersionsPreserveHistory(int firstPrice)
    {
        using var store = new CandidateTestStore();
        var candidate = await store.Service.CreateCandidate(NewCandidate(), Token);
        var request = Estimate(candidate.Id);
        request.Items[0].EstimatedAmount = firstPrice;
        await store.Service.CreateCandidateEstimate(request, Token);
        store.Context.ChangeTracker.Clear();
        Assert.Equal((decimal)firstPrice, (await store.Service.GetCandidateDetails(candidate.Id, Token)).AskingPrice);

        request.Items[0].EstimatedAmount = 2000;
        await store.Service.CreateCandidateEstimate(request, Token);
        store.Context.ChangeTracker.Clear();
        var details = await store.Service.GetCandidateDetails(candidate.Id, Token);
        Assert.Equal(2000m, details.AskingPrice);
        Assert.Equal(2000m, Assert.Single((await store.Service.GetCandidates(new(), Token)).Items).AskingPrice);
        Assert.Equal(2000m, details.LatestEstimate!.Items.Single(item => item.Category == CostCategory.Purchase).EstimatedAmount);
        Assert.Equal((decimal)firstPrice, details.EstimateHistory.Single(item => item.Version == 1).Items.Single(item => item.Category == CostCategory.Purchase).EstimatedAmount);
        Assert.Empty(await store.Context.FinancialTransactions.ToListAsync());
    }

    [Fact]
    public async Task FailedEstimateSaveRollsBackNegotiatedPriceAndHistoryTogether()
    {
        FailingSaveUnitOfWork failing = null!;
        using var store = new CandidateTestStore(inner => failing = new FailingSaveUnitOfWork(inner));
        var candidate = await store.Service.CreateCandidate(NewCandidate(), Token);
        var first = await store.Service.CreateCandidateEstimate(Estimate(candidate.Id), Token);
        failing.FailAfterSave = true;
        var request = Estimate(candidate.Id);
        request.Items[0].EstimatedAmount = 2200;
        await Assert.ThrowsAsync<InvalidOperationException>(() => store.Service.CreateCandidateEstimate(request, Token));
        store.Context.ChangeTracker.Clear();
        var details = await store.Service.GetCandidateDetails(candidate.Id, Token);
        Assert.Equal(3000m, details.AskingPrice);
        Assert.Equal(first.Id, Assert.Single(details.EstimateHistory).Id);
        Assert.Equal(5, await store.Context.CandidateEstimateItems.CountAsync());
        Assert.Empty(await store.Context.FinancialTransactions.ToListAsync());
    }

    private sealed class FailingSaveUnitOfWork(IUnitOfWork inner) : UnitOfWorkDecorator(inner)
    {
        public bool FailAfterSave { get; set; }
        public override async Task<int> SaveChangesAsync(CancellationToken token)
        {
            var count = await base.SaveChangesAsync(token);
            if (FailAfterSave) throw new InvalidOperationException("Simulated failure after database write");
            return count;
        }
    }

    [Fact]
    public async Task ApprovalRequiresEstimateAndRejectionPreservesNotesAndTimestamp()
    {
        using var store = new CandidateTestStore();
        var candidate = await store.Service.CreateCandidate(NewCandidate(), Token);
        await AssertDomainError(CandidateErrorCode.Candidate_CannotApproveWithoutEstimate, () => store.Service.ApproveCandidate(candidate.Id, Token));
        await store.Service.CreateCandidateEstimate(Estimate(candidate.Id), Token);
        var approved = await store.Service.ApproveCandidate(candidate.Id, Token);
        Assert.Equal(CandidateStatus.Approved, approved.Status);
        Assert.False(approved.LatestEstimate!.IsDecisionSnapshot);
        Assert.Equal(CandidateStatus.Approved, (await store.Service.ApproveCandidate(candidate.Id, Token)).Status);

        var rejected = await store.Service.RejectCandidate(candidate.Id, new() { Reason = "Too expensive" }, Token);
        Assert.Equal(CandidateStatus.Rejected, rejected.Status);
        Assert.Equal(store.Clock.Now, rejected.RejectedAt);
        Assert.Equal("Original evaluation\nRejection reason: Too expensive", rejected.Notes);
        store.Clock.Now = store.Clock.Now.AddHours(1);
        var repeated = await store.Service.RejectCandidate(candidate.Id, new() { Reason = "Different reason" }, Token);
        Assert.Equal(rejected.RejectedAt, repeated.RejectedAt);
        Assert.Equal(rejected.Notes, repeated.Notes);
        await AssertDomainError(CandidateErrorCode.Candidate_CannotApproveClosedCandidate, () => store.Service.ApproveCandidate(candidate.Id, Token));
        await AssertDomainError(CandidateErrorCode.Candidate_CannotAddEstimateToClosedCandidate, () => store.Service.CreateCandidateEstimate(Estimate(candidate.Id), Token));
    }

    [Fact]
    public async Task PurchasedCandidatesCannotBeApprovedRejectedOrGivenNewEstimates()
    {
        using var store = new CandidateTestStore();
        var candidate = await store.Service.CreateCandidate(NewCandidate(), Token);
        var entity = await store.Context.Candidates.FindAsync(candidate.Id);
        entity!.Status = CandidateStatus.Purchased;
        await store.Context.SaveChangesAsync();

        await AssertDomainError(CandidateErrorCode.Candidate_CannotApproveClosedCandidate, () => store.Service.ApproveCandidate(candidate.Id, Token));
        await AssertDomainError(CandidateErrorCode.Candidate_CannotRejectPurchasedCandidate, () => store.Service.RejectCandidate(candidate.Id, new(), Token));
        await AssertDomainError(CandidateErrorCode.Candidate_CannotAddEstimateToClosedCandidate, () => store.Service.CreateCandidateEstimate(Estimate(candidate.Id), Token));
        Assert.Equal(CandidateStatus.Purchased, (await store.Service.GetCandidateDetails(candidate.Id, Token)).Status);
    }

    [Fact]
    public async Task MissingCandidatesUseSameNotFoundPattern()
    {
        using var store = new CandidateTestStore();
        await AssertDomainError(CandidateErrorCode.Candidate_NotFound, () => store.Service.GetCandidateDetails(999, Token));
        await AssertDomainError(CandidateErrorCode.Candidate_NotFound, () => store.Service.GetEstimateHistory(999, Token));
        await AssertDomainError(CandidateErrorCode.Candidate_NotFound, () => store.Service.CreateCandidateEstimate(Estimate(999), Token));
        await AssertDomainError(CandidateErrorCode.Candidate_NotFound, () => store.Service.ApproveCandidate(999, Token));
        await AssertDomainError(CandidateErrorCode.Candidate_NotFound, () => store.Service.RejectCandidate(999, new(), Token));
    }

    [Fact]
    public async Task ListUsesExistingPaginationAndTextFilter()
    {
        using var store = new CandidateTestStore();
        await store.Service.CreateCandidate(NewCandidate(), Token);
        await store.Service.CreateCandidate(new() { Make = "Audi", Model = "Q3", AskingPrice = 5000 }, Token);
        var page = await store.Service.GetCandidates(new() { Limit = 1, Offset = 1 }, Token);
        Assert.Equal(2, page.TotalCount);
        Assert.Equal("BMW", Assert.Single(page.Items).Make);
        var search = await store.Service.GetCandidates(new() { TextFilter = "aUDi" }, Token);
        Assert.Equal("Audi", Assert.Single(search.Items).Make);
        Assert.Equal(1, search.TotalCount);
        Assert.Equal(2, (await store.Service.GetCandidates(new() { GetAllData = true }, Token)).Items.Count);
        await AssertDomainError(CandidateErrorCode.Candidate_InvalidPagination, () => store.Service.GetCandidates(new() { Limit = 0 }, Token));
    }

    [Fact]
    public async Task TransactionRollsBackAlreadySavedGraph()
    {
        using var store = new CandidateTestStore();
        var candidate = await store.Service.CreateCandidate(NewCandidate(), Token);
        await Assert.ThrowsAsync<InvalidOperationException>(() => store.UnitOfWork.ExecuteInTransaction<int>(async token =>
        {
            store.Context.CandidateEstimates.Add(new CandidateEstimate
            {
                CandidateId = candidate.Id, Version = 1,
                CandidateEstimateItems = [new() { Category = CostCategory.Repair, Description = "Repair", EstimatedAmount = 25 }]
            });
            await store.UnitOfWork.SaveChangesAsync(token);
            throw new InvalidOperationException("Simulated failure after saving");
        }, Token));

        Assert.Empty(store.Context.ChangeTracker.Entries());
        Assert.Empty(await store.Context.CandidateEstimates.ToListAsync());
        Assert.Empty(await store.Context.CandidateEstimateItems.ToListAsync());
        Assert.Single(await store.Context.Candidates.ToListAsync());
    }

    [Fact]
    public async Task SerializationFailuresBecomeRetryableConflicts()
    {
        using var store = new CandidateTestStore();
        var exception = await Assert.ThrowsAsync<DBConcurrencyException>(() =>
            store.UnitOfWork.ExecuteInTransaction<int>(_ => throw new PostgresException(
                "Serialization failure", "ERROR", "ERROR", PostgresErrorCodes.SerializationFailure), Token));
        Assert.Contains("Retry", exception.Message);
    }
    private static async Task AssertDomainError(CandidateErrorCode expected, Func<Task> action)
    {
        var exception = await Assert.ThrowsAsync<DomainErrorException>(action);
        Assert.Equal(expected, exception.ErrorMessage.ErrorCode);
    }
}
