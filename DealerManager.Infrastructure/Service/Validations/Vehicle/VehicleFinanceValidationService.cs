#nullable enable
using System.Diagnostics.CodeAnalysis;
using DealerManager.Application.Dtos.Vehicle;
using DealerManager.Application.IRepository;
using DealerManager.Application.IService.DomainValidations;
using DealerManager.Application.IService.Validations.Vehicle;
using DealerManager.Domain.Entities;
using DealerManager.Domain.Enums;
using DealerManager.Domain.Enums.DomainValidations.VehicleErrorCodes;
using VehicleEntity = DealerManager.Domain.Entities.Vehicle;

namespace DealerManager.Infrastructure.Service.Validations.Vehicle
{
    public class VehicleFinanceValidationService : IVehicleFinanceValidationService
    {
        private readonly IDomainValidatorService domainValidatorService;
        private readonly IVehicleValidationService vehicleValidationService;
        private readonly IUnitOfWork unitOfWork;

        public VehicleFinanceValidationService(IDomainValidatorService domainValidatorService,
            IVehicleValidationService vehicleValidationService, IUnitOfWork unitOfWork)
        {
            this.domainValidatorService = domainValidatorService;
            this.vehicleValidationService = vehicleValidationService;
            this.unitOfWork = unitOfWork;
        }

        public void UpdateCostPlanValidation(UpdateVehicleCostPlanItemRequest request)
        {
            vehicleValidationService.ValidateProperties(request);
            if (request.Description != null && string.IsNullOrWhiteSpace(request.Description))
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_ExpenseDescriptionRequired, errorText: "Description must not be blank.");
        }

        public void CostPlanItemValidation([NotNull] VehicleCostPlanItem? item, int vehicleId)
        {
            if (item == null || item.VehicleId != vehicleId)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_CostPlanItemNotFoundForVehicle, errorText: "The cost plan item does not belong to this vehicle.");
        }

        public void PayablePlanValidation([NotNull] VehicleCostPlanItemDto? item)
        {
            if (item == null)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_CostPlanItemNotFoundForVehicle, errorText: "The cost plan item does not belong to this vehicle.");
            if (item.IsCancelled)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_CannotPayCancelledCostPlanItem, errorText: "A cancelled forecast cannot be paid.");
            var target = item.CommittedAmount ?? item.CurrentEstimatedAmount ?? 0m;
            if (target <= 0)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_CostPlanAmountMustBePositive, errorText: "Set a positive current forecast before confirming payment.");
            if (item.ActualPaid >= target)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_CostPlanItemAlreadyPaid, errorText: "This forecast has already been paid.");
        }

        public void PaymentConfirmationValidation(ConfirmVehiclePaymentRequest request, decimal amount, int accountId)
        {
            if (request.ExpectedAmount != amount || request.ExpectedCapitalAccountId != accountId)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_PaymentChangedSincePreview, errorText: "The payment has changed. Review a fresh preview before confirming.");
        }

        public void UnplannedExpenseValidation(AddVehicleExpenseRequest request)
        {
            if (request.CostPlanItemId != null)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_PlannedExpenseRequiresPaymentConfirmation, errorText: "Use the cost plan payment confirmation for planned expenses.");
        }

        public void ExpenseAccountValidation(AddVehicleExpenseRequest request, int accountId)
        {
            if (request.CapitalAccountId is { } requestedAccount && requestedAccount != accountId)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_ExpenseMustUsePurchaseAccount, errorText: "Expenses must use the vehicle purchase account.");
        }

        public void PayableVehicleValidation(VehicleEntity vehicle)
        {
            if (vehicle.Status == VehicleStatus.Sold)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_CannotAddExpenseToSoldVehicle, errorText: "Expenses cannot be added to a sold vehicle.");
        }

        public void PurchaseAccountCountValidation(int count)
        {
            if (count == 0)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_PurchaseAccountNotFound, errorText: "The vehicle purchase account could not be found.");
            if (count != 1)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_PurchaseAccountNotUnique, errorText: "A unique vehicle purchase account could not be determined.");
        }

        public void PurchaseAccountValidation([NotNull] CapitalAccount? account)
        {
            if (account == null)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_PurchaseAccountNotFound, errorText: "The vehicle purchase account could not be found.");
            CapitalAccountValidation(account);
        }

        public void CapitalAccountValidation([NotNull] CapitalAccount? account)
        {
            if (account == null)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_CapitalAccountNotFound, errorText: "Capital account not found.");
            if (!account.IsActive)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_CapitalAccountInactive, errorText: "The capital account is inactive.");
            if (!string.Equals(account.Currency.Trim(), "EUR", StringComparison.OrdinalIgnoreCase))
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_CapitalAccountCurrencyMustBeEur, errorText: "Vehicle operations require an EUR capital account.");
        }

        public void AvailableCapitalValidation(decimal balance, decimal amount)
        {
            if (balance < amount)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_InsufficientCapital, errorText: "Insufficient available capital for this expense.");
        }

        public void ReversalRequestValidation(ReverseVehicleExpenseRequest request)
        {
            if (request != null && string.IsNullOrWhiteSpace(request.Reason))
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_ExpenseCorrectionReasonRequired, errorText: "A reason is required.");
            vehicleValidationService.ValidateProperties(request);
        }

        public void CorrectionRequestValidation(CorrectVehicleExpenseRequest request)
        {
            if (request != null && string.IsNullOrWhiteSpace(request.Reason))
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_ExpenseCorrectionReasonRequired, errorText: "A correction reason is required.");
            if (request != null && string.IsNullOrWhiteSpace(request.Description))
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_ExpenseDescriptionRequired, errorText: "Description must not be blank.");
            vehicleValidationService.ValidateProperties(request);
        }

        public void ExpenseForCorrectionValidation([NotNull] VehicleExpense? expense, int vehicleId)
        {
            if (expense == null)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_ExpenseNotFoundForVehicle, errorText: "Expense not found for this vehicle.");
            if (expense.IsReversed)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_ExpenseAlreadyReversed, errorText: "This expense has already been reversed or corrected.");
            var payment = expense.FinancialTransaction;
            if (payment == null || payment.VehicleId != vehicleId || payment.Type != TransactionType.VehicleExpense
                || payment.Direction != TransactionDirection.Out || payment.Amount != expense.Amount)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_ExpensePaymentMismatch, errorText: "The expense does not match its original payment.");
        }

        public async Task CorrectionValidation(VehicleExpense expense, CorrectVehicleExpenseRequest request, CancellationToken cancellationToken)
        {
            var accountId = expense.FinancialTransaction.CapitalAccountId;
            if (request.CapitalAccountId is { } requested && requested != accountId)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_ExpenseCorrectionMustUseOriginalAccount, errorText: "A correction must use the original account.");
            if (request.CostPlanItemId is { } planId && planId != expense.CostPlanItemId)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_ExpenseCorrectionMustRetainCostPlanItem, errorText: "A correction must retain the original cost plan link.");
            var account = await unitOfWork.CapitalAccounts.GetById(accountId, cancellationToken);
            if (account == null || !account.IsActive)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_CapitalAccountInactive, errorText: "The original account is inactive.");
            if (expense.CostPlanItemId.HasValue && request.Category != expense.Category)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_PlannedExpenseCategoryCannotChange, errorText: "A planned expense must retain its category.");
        }
    }
}
