namespace DealerManager.Domain.Enums.DomainValidations.VehicleErrorCodes
{
    public enum VehicleErrorCode
    {
        // Vehicle data, lookup and operational status.
        Vehicle_NotFound,
        Vehicle_InvalidRequest,
        Vehicle_InvalidPagination,
        Vehicle_StatusChangeRequiresBusinessAction,
        Vehicle_OnlyOperationalStatusAllowed,
        Vehicle_AlreadyInRequestedStatus,

        // Cost plans, expenses and payment confirmation.
        Vehicle_ExpenseDescriptionRequired,
        Vehicle_CostPlanItemNotFoundForVehicle,
        Vehicle_CannotPayCancelledCostPlanItem,
        Vehicle_CostPlanAmountMustBePositive,
        Vehicle_CostPlanItemAlreadyPaid,
        Vehicle_PaymentChangedSincePreview,
        Vehicle_PlannedExpenseRequiresPaymentConfirmation,
        Vehicle_CannotAddExpenseToSoldVehicle,
        Vehicle_PurchaseAccountNotFound,
        Vehicle_PurchaseAccountNotUnique,
        Vehicle_ExpenseMustUsePurchaseAccount,
        Vehicle_CapitalAccountNotFound,
        Vehicle_CapitalAccountInactive,
        Vehicle_CapitalAccountCurrencyMustBeEur,
        Vehicle_InsufficientCapital,
        Vehicle_FinancialAmountOverflow,

        // Expense reversal and correction.
        Vehicle_ExpenseNotFoundForVehicle,
        Vehicle_ExpenseAlreadyReversed,
        Vehicle_ExpensePaymentMismatch,
        Vehicle_ExpenseCorrectionReasonRequired,
        Vehicle_ExpenseCorrectionMustUseOriginalAccount,
        Vehicle_ExpenseCorrectionMustRetainCostPlanItem,
        Vehicle_PlannedExpenseCategoryCannotChange,

        // Listing and reservation.
        Vehicle_AlreadyListed,
        Vehicle_MustBeReadyForSaleToList,
        Vehicle_MustBeListedToReserve,
        Vehicle_ActiveListingRequired,
        Vehicle_ActiveReservationAlreadyExists,
        Vehicle_DepositExceedsListingPrice,
        Vehicle_ReservationExpiryBeforeReservation,
        Vehicle_ReservationNotFound,
        Vehicle_CannotCancelInactiveReservation,
        Vehicle_ReservationCancellationBeforeReservation,
        Vehicle_InsufficientCapitalForDepositRefund,

        // Sale.
        Vehicle_AlreadySold,
        Vehicle_MustBeListedOrReservedToSell,
        Vehicle_StatusAndActiveReservationMismatch,
        Vehicle_SalePriceBelowDeposit,
        Vehicle_SaleBeforeReservation,

        // Photos and documents.
        Vehicle_PhotoNotFound,
        Vehicle_DocumentNotFound,
        Vehicle_DocumentFileRequired,
        Vehicle_InvalidPhotoUploadCount,
        Vehicle_PrimaryPhotoChangedConcurrently,
        Vehicle_FileContentUnavailable,
        Vehicle_FileEmpty,
        Vehicle_FileTooLarge,
        Vehicle_InvalidFileName,
        Vehicle_UnsupportedFileType,
        Vehicle_FileStreamMustBeSeekable,
        Vehicle_FileSignatureMismatch
    }
}
