#nullable enable
using System.Diagnostics.CodeAnalysis;
using DealerManager.Application.Dtos.Vehicle;
using DealerManager.Domain.Entities;
using VehicleEntity = DealerManager.Domain.Entities.Vehicle;

namespace DealerManager.Application.IService.Validations.Vehicle
{
    public interface IVehicleFinanceValidationService
    {
        void UpdateCostPlanValidation(UpdateVehicleCostPlanItemRequest request);
        void CostPlanItemValidation([NotNull] VehicleCostPlanItem? item, int vehicleId);
        void PayablePlanValidation([NotNull] VehicleCostPlanItemDto? item);
        void PaymentConfirmationValidation(ConfirmVehiclePaymentRequest request, decimal amount, int accountId);
        void UnplannedExpenseValidation(AddVehicleExpenseRequest request);
        void ExpenseAccountValidation(AddVehicleExpenseRequest request, int accountId);
        void PayableVehicleValidation(VehicleEntity vehicle);
        void PurchaseAccountCountValidation(int count);
        void PurchaseAccountValidation([NotNull] CapitalAccount? account);
        void CapitalAccountValidation([NotNull] CapitalAccount? account);
        void AvailableCapitalValidation(decimal balance, decimal amount);
        void ReversalRequestValidation(ReverseVehicleExpenseRequest request);
        void CorrectionRequestValidation(CorrectVehicleExpenseRequest request);
        void ExpenseForCorrectionValidation([NotNull] VehicleExpense? expense, int vehicleId);
        Task CorrectionValidation(VehicleExpense expense, CorrectVehicleExpenseRequest request, CancellationToken cancellationToken);
    }
}
