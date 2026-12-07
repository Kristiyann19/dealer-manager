using DealerManager.Domain.Enums.DomainValidations.VehicleErrorCodes;

namespace DealerManager.WebAPI.ExceptionHandling
{
    internal static class VehicleDomainErrors
    {
        public static int StatusCode(VehicleErrorCode code) => code switch
        {
            VehicleErrorCode.Vehicle_NotFound or
            VehicleErrorCode.Vehicle_CapitalAccountNotFound or
            VehicleErrorCode.Vehicle_ReservationNotFound or
            VehicleErrorCode.Vehicle_PhotoNotFound or
            VehicleErrorCode.Vehicle_DocumentNotFound or
            VehicleErrorCode.Vehicle_FileContentUnavailable => StatusCodes.Status404NotFound,

            VehicleErrorCode.Vehicle_StatusChangeRequiresBusinessAction or
            VehicleErrorCode.Vehicle_OnlyOperationalStatusAllowed or
            VehicleErrorCode.Vehicle_AlreadyInRequestedStatus or
            VehicleErrorCode.Vehicle_CostPlanItemNotFoundForVehicle or
            VehicleErrorCode.Vehicle_CannotPayCancelledCostPlanItem or
            VehicleErrorCode.Vehicle_CostPlanAmountMustBePositive or
            VehicleErrorCode.Vehicle_CostPlanItemAlreadyPaid or
            VehicleErrorCode.Vehicle_PaymentChangedSincePreview or
            VehicleErrorCode.Vehicle_PlannedExpenseRequiresPaymentConfirmation or
            VehicleErrorCode.Vehicle_CannotAddExpenseToSoldVehicle or
            VehicleErrorCode.Vehicle_PurchaseAccountNotFound or
            VehicleErrorCode.Vehicle_PurchaseAccountNotUnique or
            VehicleErrorCode.Vehicle_ExpenseMustUsePurchaseAccount or
            VehicleErrorCode.Vehicle_CapitalAccountInactive or
            VehicleErrorCode.Vehicle_CapitalAccountCurrencyMustBeEur or
            VehicleErrorCode.Vehicle_InsufficientCapital or
            VehicleErrorCode.Vehicle_ExpenseNotFoundForVehicle or
            VehicleErrorCode.Vehicle_ExpenseAlreadyReversed or
            VehicleErrorCode.Vehicle_ExpensePaymentMismatch or
            VehicleErrorCode.Vehicle_ExpenseCorrectionMustUseOriginalAccount or
            VehicleErrorCode.Vehicle_ExpenseCorrectionMustRetainCostPlanItem or
            VehicleErrorCode.Vehicle_PlannedExpenseCategoryCannotChange or
            VehicleErrorCode.Vehicle_AlreadyListed or
            VehicleErrorCode.Vehicle_MustBeReadyForSaleToList or
            VehicleErrorCode.Vehicle_MustBeListedToReserve or
            VehicleErrorCode.Vehicle_ActiveListingRequired or
            VehicleErrorCode.Vehicle_ActiveReservationAlreadyExists or
            VehicleErrorCode.Vehicle_DepositExceedsListingPrice or
            VehicleErrorCode.Vehicle_CannotCancelInactiveReservation or
            VehicleErrorCode.Vehicle_InsufficientCapitalForDepositRefund or
            VehicleErrorCode.Vehicle_AlreadySold or
            VehicleErrorCode.Vehicle_MustBeListedOrReservedToSell or
            VehicleErrorCode.Vehicle_StatusAndActiveReservationMismatch or
            VehicleErrorCode.Vehicle_SalePriceBelowDeposit or
            VehicleErrorCode.Vehicle_PrimaryPhotoChangedConcurrently => StatusCodes.Status409Conflict,

            _ => StatusCodes.Status400BadRequest
        };

        // Preserve the current vehicle UI codes while clients migrate to errorCode.
        public static string LegacyCode(VehicleErrorCode code) => code switch
        {
            VehicleErrorCode.Vehicle_StatusChangeRequiresBusinessAction => "statusLocked",
            VehicleErrorCode.Vehicle_OnlyOperationalStatusAllowed => "operationalStatusOnly",
            VehicleErrorCode.Vehicle_AlreadyInRequestedStatus => "sameStatus",
            VehicleErrorCode.Vehicle_CostPlanItemNotFoundForVehicle => "planMismatch",
            VehicleErrorCode.Vehicle_CannotPayCancelledCostPlanItem => "cancelledPlan",
            VehicleErrorCode.Vehicle_CostPlanAmountMustBePositive => "invalidPlanAmount",
            VehicleErrorCode.Vehicle_CostPlanItemAlreadyPaid => "alreadyPaid",
            VehicleErrorCode.Vehicle_PaymentChangedSincePreview => "paymentChanged",
            VehicleErrorCode.Vehicle_PlannedExpenseRequiresPaymentConfirmation => "confirmationRequired",
            VehicleErrorCode.Vehicle_CannotAddExpenseToSoldVehicle => "sold",
            VehicleErrorCode.Vehicle_PurchaseAccountNotFound => "purchaseAccountMissing",
            VehicleErrorCode.Vehicle_PurchaseAccountNotUnique => "purchaseAccountMissing",
            VehicleErrorCode.Vehicle_ExpenseMustUsePurchaseAccount => "purchaseAccountMismatch",
            VehicleErrorCode.Vehicle_CapitalAccountInactive => "inactive",
            VehicleErrorCode.Vehicle_CapitalAccountCurrencyMustBeEur => "currency",
            VehicleErrorCode.Vehicle_InsufficientCapital => "insufficientCapital",
            VehicleErrorCode.Vehicle_ExpenseNotFoundForVehicle => "expenseNotFound",
            VehicleErrorCode.Vehicle_ExpenseAlreadyReversed => "expenseAlreadyReversed",
            VehicleErrorCode.Vehicle_ExpensePaymentMismatch => "expensePaymentMismatch",
            VehicleErrorCode.Vehicle_ExpenseCorrectionMustUseOriginalAccount => "purchaseAccountMismatch",
            VehicleErrorCode.Vehicle_ExpenseCorrectionMustRetainCostPlanItem => "planMismatch",
            VehicleErrorCode.Vehicle_PlannedExpenseCategoryCannotChange => "planCategoryLocked",
            VehicleErrorCode.Vehicle_AlreadyListed => "alreadyListed",
            VehicleErrorCode.Vehicle_MustBeReadyForSaleToList => "notReadyForListing",
            VehicleErrorCode.Vehicle_MustBeListedToReserve => "notListedForReservation",
            VehicleErrorCode.Vehicle_ActiveListingRequired => "activeListingRequired",
            VehicleErrorCode.Vehicle_ActiveReservationAlreadyExists => "activeReservationExists",
            VehicleErrorCode.Vehicle_DepositExceedsListingPrice => "depositExceedsPrice",
            VehicleErrorCode.Vehicle_CannotCancelInactiveReservation => "reservationNotActive",
            VehicleErrorCode.Vehicle_InsufficientCapitalForDepositRefund => "insufficientCapital",
            VehicleErrorCode.Vehicle_AlreadySold => "alreadySold",
            VehicleErrorCode.Vehicle_MustBeListedOrReservedToSell => "notListedForSale",
            VehicleErrorCode.Vehicle_StatusAndActiveReservationMismatch => "reservationNotActive",
            VehicleErrorCode.Vehicle_SalePriceBelowDeposit => "saleBelowDeposit",
            VehicleErrorCode.Vehicle_PhotoNotFound => "notFound",
            VehicleErrorCode.Vehicle_DocumentNotFound => "notFound",
            VehicleErrorCode.Vehicle_DocumentFileRequired => "empty",
            VehicleErrorCode.Vehicle_InvalidPhotoUploadCount => "photoCount",
            VehicleErrorCode.Vehicle_PrimaryPhotoChangedConcurrently => "conflict",
            VehicleErrorCode.Vehicle_FileContentUnavailable => "missingContent",
            VehicleErrorCode.Vehicle_FileEmpty => "empty",
            VehicleErrorCode.Vehicle_FileTooLarge => "tooLarge",
            VehicleErrorCode.Vehicle_InvalidFileName => "invalidName",
            VehicleErrorCode.Vehicle_UnsupportedFileType => "unsupported",
            VehicleErrorCode.Vehicle_FileStreamMustBeSeekable => "invalidContent",
            VehicleErrorCode.Vehicle_FileSignatureMismatch => "invalidContent",
            _ => code.ToString()
        };
    }
}
