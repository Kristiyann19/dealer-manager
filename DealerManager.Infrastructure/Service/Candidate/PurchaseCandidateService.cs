using DealerManager.Application.Dtos.Candidate;
using DealerManager.Application.IRepository;
using DealerManager.Application.IService.Candidate;
using DealerManager.Application.IService.Finance;
using DealerManager.Domain.Entities;
using DealerManager.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using DealerManager.Application.IService.Validations.Candidate;
using VehicleEntity = DealerManager.Domain.Entities.Vehicle;

namespace DealerManager.Infrastructure.Service.Candidate;

public class PurchaseCandidateService(
    ICapitalAccountService finance, IUnitOfWork unitOfWork, TimeProvider clock,
    IPurchaseCandidateValidationService purchaseCandidateValidationService) : IPurchaseCandidateService
{
    public Task<PurchaseCandidateResultDto> PurchaseCandidate(int candidateId, PurchaseCandidateRequest request, CancellationToken cancellationToken)
    {
        purchaseCandidateValidationService.ValidateProperties(request);
        return unitOfWork.ExecuteInTransaction(async token =>
        {
            var candidate = await unitOfWork.Candidates.GetById(candidateId, token, query => query.AsTracking()
                .Include(c => c.CandidateEstimates).ThenInclude(e => e.CandidateEstimateItems));
            await purchaseCandidateValidationService.PurchaseValidation(candidate, token);
            var estimate = candidate.CandidateEstimates.OrderByDescending(e => e.Version).ThenByDescending(e => e.Id).First();
            var account = await unitOfWork.CapitalAccounts.GetById(request.CapitalAccountId, token);
            purchaseCandidateValidationService.CapitalAccountValidation(account);
            var previousBalance = await finance.GetBalance(account.Id, token);
            purchaseCandidateValidationService.AvailableCapitalValidation(previousBalance, request.ActualPurchasePrice);

            var now = clock.GetUtcNow();
            var purchaseDate = request.PurchaseDate?.ToUniversalTime() ?? now;
            estimate.IsDecisionSnapshot = true;
            candidate.Status = CandidateStatus.Purchased;
            candidate.PurchasedAt = purchaseDate;
            var vehicle = new VehicleEntity
            {
                SourceCandidateId = candidate.Id, Make = candidate.Make, Model = candidate.Model,
                Year = candidate.Year.Value, Mileage = candidate.Mileage, Vin = candidate.Vin,
                Status = VehicleStatus.Purchased, PurchaseDate = purchaseDate, CreatedAt = now,
                VehicleCostPlanItems = estimate.CandidateEstimateItems.Where(i => i.Category != CostCategory.Purchase)
                    .Select(i => new VehicleCostPlanItem
                    {
                        Category = i.Category, Description = i.Description, CurrentEstimatedAmount = i.EstimatedAmount,
                        CommittedAmount = null, IsCancelled = false, CreatedAt = now
                    }).ToList()
            };
            // Keep inverse navigations unset when passing a new graph to the existing repository.
            await unitOfWork.Vehicles.Create(vehicle);
            await unitOfWork.SaveChangesAsync(token);
            await unitOfWork.FinancialTransactions.Create(new FinancialTransaction
            {
                CapitalAccountId = account.Id, VehicleId = vehicle.Id,
                Type = TransactionType.VehiclePurchase, Direction = TransactionDirection.Out,
                Amount = request.ActualPurchasePrice, Description = $"Purchase of {vehicle.Make} {vehicle.Model}",
                OccurredAt = purchaseDate, CreatedAt = now
            });
            await unitOfWork.SaveChangesAsync(token);
            return new PurchaseCandidateResultDto
            {
                CandidateId = candidate.Id, VehicleId = vehicle.Id, CapitalAccountId = account.Id,
                ActualPurchasePrice = request.ActualPurchasePrice, PurchaseDate = purchaseDate,
                PreviousBalance = previousBalance, RemainingBalance = await finance.GetBalance(account.Id, token)
            };
        }, cancellationToken);
    }
}
