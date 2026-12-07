namespace DealerManager.Domain.Enums.DomainValidations.CandidateErrorCodes
{
    public enum CandidateErrorCode
    {
        // Candidate data and lookup.
        Candidate_NotFound,
        Candidate_InvalidRequest,
        Candidate_InvalidPagination,
        Candidate_InvalidYear,
        Candidate_AskingPriceRequiredForDirectPurchase,
        Candidate_AskingPriceNotAllowedForAuction,

        // Approval, rejection and estimates.
        Candidate_CannotApproveClosedCandidate,
        Candidate_CannotApproveWithoutEstimate,
        Candidate_CannotRejectPurchasedCandidate,
        Candidate_CannotAddEstimateToClosedCandidate,
        Candidate_EstimateItemsRequired,
        Candidate_EstimateMustContainExactlyOnePurchaseItem,
        Candidate_EstimateVersionLimitReached,
        Candidate_FinancialAmountOverflow,

        // Auction details and calculations.
        Candidate_AuctionDetailsRequired,
        Candidate_AuctionDetailsNotAllowedForDirectPurchase,
        Candidate_AuctionCandidateRequired,
        Candidate_CannotEditClosedCandidate,
        Candidate_CannotEvaluateClosedCandidate,
        Candidate_InvalidAuctionListingUrl,
        Candidate_AuctionTermsRequired,
        Candidate_AuctionTermsNotAllowedForDirectPurchase,
        Candidate_AuctionFeeMustBeConfiguredInTerms,
        Candidate_InvalidAuctionCalculationInputs,
        Candidate_AuctionFeePercentageOutOfRange,
        Candidate_MinimumAuctionFeeRequiresPercentageFee,
        Candidate_InvalidMonetaryPrecision,

        // Purchase and funding.
        Candidate_CannotPurchaseWithoutConfirmedAuctionOutcome,
        Candidate_CannotPurchaseUnlessApproved,
        Candidate_AlreadyPurchased,
        Candidate_CannotPurchaseWithoutEstimate,
        Candidate_DecisionSnapshotAlreadyExists,
        Candidate_ValidYearRequiredForPurchase,
        Candidate_CapitalAccountNotFound,
        Candidate_CapitalAccountInactive,
        Candidate_CapitalAccountCurrencyMustBeEur,
        Candidate_InsufficientCapital,
        Candidate_CannotUpdateAuctionDetailsForDirectPurchase
    }
}
